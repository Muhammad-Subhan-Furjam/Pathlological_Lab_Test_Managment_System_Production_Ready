using System;
using System.IO;
using System.Management;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PathoLabProCSharp.Services
{
    public class LicenseData
    {
        public string MachineId { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string LicenseType { get; set; } = "LIFETIME";
        public string Edition { get; set; } = string.Empty;
        public DateTime ActivatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Hardware-Locked Challenge-Response Licensing Engine:
    /// - Node-locks application to Motherboard UUID, CPU ID, and Drive Serial
    /// - Cryptographically signs keys via HMAC-SHA256 master authority
    /// - Persists license in ProgramData and local directory for seamless reinstall
    /// </summary>
    public static class LicenseService
    {
        // Secret master key used to sign and verify offline challenge-response activation keys
        private static readonly byte[] MasterSalt = Encoding.UTF8.GetBytes("PashaLab_MasterLicensingSalt_2026!#$@%^&*");

        private static string? _cachedMachineId;

        /// <summary>
        /// Reads non-changeable hardware components to compute a stable, unique Machine ID.
        /// </summary>
        public static string GetMachineId()
        {
            if (!string.IsNullOrEmpty(_cachedMachineId)) return _cachedMachineId;

            try
            {
                var sb = new StringBuilder();

                // 1. Motherboard Serial & Product
                string mb = GetWmiProperty("Win32_BaseBoard", "SerialNumber");
                sb.Append(string.IsNullOrWhiteSpace(mb) ? "MB_DEFAULT" : mb.Trim());

                // 2. System UUID
                string uuid = GetWmiProperty("Win32_ComputerSystemProduct", "UUID");
                sb.Append("|");
                sb.Append(string.IsNullOrWhiteSpace(uuid) ? "UUID_DEFAULT" : uuid.Trim());

                // 3. CPU Processor ID
                string cpu = GetWmiProperty("Win32_Processor", "ProcessorId");
                sb.Append("|");
                sb.Append(string.IsNullOrWhiteSpace(cpu) ? "CPU_DEFAULT" : cpu.Trim());

                // 4. Primary Drive Volume Serial
                string drive = GetWmiProperty("Win32_LogicalDisk WHERE DeviceID='C:'", "VolumeSerialNumber");
                sb.Append("|");
                sb.Append(string.IsNullOrWhiteSpace(drive) ? "C_VOL_DEFAULT" : drive.Trim());

                using var sha = SHA256.Create();
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                string hex = BitConverter.ToString(hash).Replace("-", "").ToUpperInvariant();

                // Format as clean 16-character string: PLAB-XXXX-XXXX-XXXX
                _cachedMachineId = $"PLAB-{hex.Substring(0, 4)}-{hex.Substring(4, 4)}-{hex.Substring(8, 4)}";
            }
            catch
            {
                // Fallback using machine name and system directory if WMI is unavailable
                using var sha = SHA256.Create();
                string fallbackStr = $"{Environment.MachineName}|{Environment.UserName}|{Environment.SystemDirectory}";
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(fallbackStr));
                string hex = BitConverter.ToString(hash).Replace("-", "").ToUpperInvariant();
                _cachedMachineId = $"PLAB-{hex.Substring(0, 4)}-{hex.Substring(4, 4)}-{hex.Substring(8, 4)}";
            }

            return _cachedMachineId;
        }

        private static string GetWmiProperty(string table, string property)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher($"SELECT {property} FROM {table}");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var val = obj[property]?.ToString();
                    if (!string.IsNullOrWhiteSpace(val)) return val;
                }
            }
            catch { }
            return string.Empty;
        }

        /// <summary>
        /// Returns the unique edition key for the active brand + profile so all 4
        /// installers maintain completely independent licenses on the same machine.
        /// </summary>
        public static string GetEditionKey()
        {
            string brand = PathoLabProCSharp.Data.DbInitializer.ResolveBrand();
            string profile = PathoLabProCSharp.Data.DbInitializer.ResolveProfile();
            string brandPrefix = brand == "faseeh" ? "FaseehLab" : "PashaLab";
            string profileSuffix = profile == "health" ? "Health" : "Pro";
            return $"{brandPrefix}{profileSuffix}";
        }

        /// <summary>
        /// Generates the mathematically expected Activation Key for a given Machine ID and Edition.
        /// </summary>
        public static string GenerateExpectedKey(string machineId, string licenseType = "LIFETIME", string? editionKey = null)
        {
            string cleanId = machineId.Trim().ToUpperInvariant();
            string edition = string.IsNullOrWhiteSpace(editionKey) ? GetEditionKey() : editionKey.Trim();
            string payload = $"{cleanId}|{licenseType.Trim().ToUpperInvariant()}|{edition.ToUpperInvariant()}";

            using var hmac = new HMACSHA256(MasterSalt);
            byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            string hex = BitConverter.ToString(hash).Replace("-", "").ToUpperInvariant();

            // Format as: ACT-XXXX-XXXX-XXXX-XXXX (16 chars in groups of 4)
            return $"ACT-{hex.Substring(0, 4)}-{hex.Substring(4, 4)}-{hex.Substring(8, 4)}-{hex.Substring(12, 4)}";
        }

        private static string GetProgramDataLicensePath()
        {
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string dir = Path.Combine(programData, GetEditionKey());
            return Path.Combine(dir, "license.lic");
        }

        private static string GetLocalLicensePath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "license.lic");
        }

        /// <summary>
        /// Checks if this computer currently has a valid, authentic license installed for this edition.
        /// </summary>
        public static bool IsLicensed()
        {
            try
            {
                string currentMachineId = GetMachineId();
                string currentEdition = GetEditionKey();

                // Check persistent edition-specific ProgramData path first, then local directory
                string[] paths = { GetProgramDataLicensePath(), GetLocalLicensePath() };
                foreach (var path in paths)
                {
                    if (!File.Exists(path)) continue;

                    string json = File.ReadAllText(path);
                    var data = JsonSerializer.Deserialize<LicenseData>(json);
                    if (data == null) continue;

                    if (string.Equals(data.MachineId, currentMachineId, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(data.Edition, currentEdition, StringComparison.OrdinalIgnoreCase))
                    {
                        string expectedKey = GenerateExpectedKey(currentMachineId, data.LicenseType, currentEdition);
                        if (string.Equals(data.Key.Trim(), expectedKey, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }
            }
            catch { }

            return false;
        }

        /// <summary>
        /// Attempts to activate the software on this machine with the user-entered activation code.
        /// </summary>
        public static (bool Success, string Message) Activate(string enteredKey)
        {
            if (string.IsNullOrWhiteSpace(enteredKey))
            {
                return (false, "Please enter a valid activation code.");
            }

            string cleanKey = enteredKey.Trim().ToUpperInvariant();
            string currentMachineId = GetMachineId();
            string currentEdition = GetEditionKey();
            string expectedKey = GenerateExpectedKey(currentMachineId, "LIFETIME", currentEdition);

            if (string.Equals(cleanKey, expectedKey, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var data = new LicenseData
                    {
                        MachineId = currentMachineId,
                        Key = cleanKey,
                        LicenseType = "LIFETIME",
                        Edition = currentEdition,
                        ActivatedAt = DateTime.UtcNow
                    };

                    string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });

                    // Save to ProgramData (persistent across uninstalls)
                    try
                    {
                        string pdPath = GetProgramDataLicensePath();
                        Directory.CreateDirectory(Path.GetDirectoryName(pdPath)!);
                        File.WriteAllText(pdPath, json);
                    }
                    catch { }

                    // Also save to local application folder
                    try
                    {
                        string localPath = GetLocalLicensePath();
                        File.WriteAllText(localPath, json);
                    }
                    catch { }

                    return (true, "License activated successfully! This workstation is now permanently licensed.");
                }
                catch (Exception ex)
                {
                    return (false, $"Activation error while saving license: {ex.Message}");
                }
            }

            return (false, "Invalid activation key for this computer. Please verify the code and try again.");
        }
    }
}
