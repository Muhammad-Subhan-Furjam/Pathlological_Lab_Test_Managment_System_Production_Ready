using System;
using System.IO;
using System.Management;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

namespace PashaLab_Activator
{
    public class LicenseData
    {
        public string MachineId { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string LicenseType { get; set; } = "LIFETIME";
        public string Edition { get; set; } = string.Empty;
        public DateTime ActivatedAt { get; set; } = DateTime.UtcNow;
    }

    public partial class MainWindow : Window
    {
        private static readonly byte[] MasterSalt = Encoding.UTF8.GetBytes("PashaLab_MasterLicensingSalt_2026!#$@%^&*");
        private readonly string _machineId;

        public MainWindow()
        {
            InitializeComponent();
            _machineId = GetMachineId();
            TxtMachineId.Text = _machineId;
            RefreshLicenseStatus();
        }

        private string GetSelectedEdition()
        {
            if (CmbEdition?.SelectedItem is System.Windows.Controls.ComboBoxItem item && item.Tag is string tag)
                return tag;
            return "PashaLabPro";
        }

        private void CmbEdition_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (IsLoaded)
            {
                TxtActivationKey.Clear();
                RefreshLicenseStatus();
            }
        }

        private void RefreshLicenseStatus()
        {
            string edition = GetSelectedEdition();
            string pdPath = GetProgramDataLicensePath(edition);
            string localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "license.lic");

            foreach (string path in new[] { pdPath, localPath })
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    var data = JsonSerializer.Deserialize<LicenseData>(File.ReadAllText(path));
                    if (data != null &&
                        string.Equals(data.MachineId, _machineId, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(data.Edition, edition, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(data.Key.Trim(), GenerateExpectedKey(_machineId, data.LicenseType, edition), StringComparison.OrdinalIgnoreCase))
                    {
                        BadgeStatus.Background = (Brush)FindResource("SuccessSoft");
                        TxtStatusBadge.Foreground = (Brush)FindResource("SuccessGreen");
                        TxtStatusBadge.Text = "Licensed (LIFETIME)";
                        TxtActivationKey.Text = data.Key;
                        TxtStatusDetails.Text = $"[{edition}] is permanently activated ({data.LicenseType}).\nLicense file: {path}";
                        return;
                    }
                }
                catch { }
            }

            BadgeStatus.Background = (Brush)FindResource("WarnSoft");
            TxtStatusBadge.Foreground = (Brush)FindResource("WarnAmber");
            TxtStatusBadge.Text = "Not Activated";
            TxtStatusDetails.Text = $"No valid license found for [{edition}] in {pdPath}. Enter your activation key above to register this workstation.";
        }

        private void BtnCopyId_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(_machineId);
            MessageBox.Show($"Machine ID copied:\n\n{_machineId}\n\nSend this ID to your administrator to obtain an activation key.", "Machine ID Copied", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnPasteKey_Click(object sender, RoutedEventArgs e)
        {
            if (Clipboard.ContainsText())
            {
                TxtActivationKey.Text = Clipboard.GetText().Trim();
            }
        }

        private void BtnActivate_Click(object sender, RoutedEventArgs e)
        {
            string cleanKey = TxtActivationKey.Text.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(cleanKey))
            {
                MessageBox.Show("Please enter or paste an activation key first.", "Key Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string edition = GetSelectedEdition();
            string expectedKey = GenerateExpectedKey(_machineId, "LIFETIME", edition);
            if (!string.Equals(cleanKey, expectedKey, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show($"Invalid activation key for [{edition}] on this workstation's Machine ID. Please verify the key and try again.", "Invalid Activation Key", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                var data = new LicenseData
                {
                    MachineId = _machineId,
                    Key = cleanKey,
                    LicenseType = "LIFETIME",
                    Edition = edition,
                    ActivatedAt = DateTime.UtcNow
                };

                string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });

                string pdPath = GetProgramDataLicensePath(edition);
                Directory.CreateDirectory(Path.GetDirectoryName(pdPath)!);
                File.WriteAllText(pdPath, json);

                RefreshLicenseStatus();
                MessageBox.Show($"[{edition}] activated successfully!\n\nYou can now launch {edition} on this computer.", "Activation Complete", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save license file:\n{ex.Message}", "Activation Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string GetProgramDataLicensePath(string edition)
        {
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            return Path.Combine(programData, edition, "license.lic");
        }

        private static string GenerateExpectedKey(string machineId, string licenseType = "LIFETIME", string edition = "PashaLabPro")
        {
            string payload = $"{machineId.Trim().ToUpperInvariant()}|{licenseType.Trim().ToUpperInvariant()}|{edition.Trim().ToUpperInvariant()}";
            using var hmac = new HMACSHA256(MasterSalt);
            byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            string hex = BitConverter.ToString(hash).Replace("-", "").ToUpperInvariant();
            return $"ACT-{hex.Substring(0, 4)}-{hex.Substring(4, 4)}-{hex.Substring(8, 4)}-{hex.Substring(12, 4)}";
        }

        private static string GetMachineId()
        {
            try
            {
                var sb = new StringBuilder();
                sb.Append(GetWmiPropertyOrDefault("Win32_BaseBoard", "SerialNumber", "MB_DEFAULT"));
                sb.Append("|");
                sb.Append(GetWmiPropertyOrDefault("Win32_ComputerSystemProduct", "UUID", "UUID_DEFAULT"));
                sb.Append("|");
                sb.Append(GetWmiPropertyOrDefault("Win32_Processor", "ProcessorId", "CPU_DEFAULT"));
                sb.Append("|");
                sb.Append(GetWmiPropertyOrDefault("Win32_LogicalDisk WHERE DeviceID='C:'", "VolumeSerialNumber", "C_VOL_DEFAULT"));

                using var sha = SHA256.Create();
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                string hex = BitConverter.ToString(hash).Replace("-", "").ToUpperInvariant();
                return $"PLAB-{hex.Substring(0, 4)}-{hex.Substring(4, 4)}-{hex.Substring(8, 4)}";
            }
            catch
            {
                using var sha = SHA256.Create();
                string fallbackStr = $"{Environment.MachineName}|{Environment.UserName}|{Environment.SystemDirectory}";
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(fallbackStr));
                string hex = BitConverter.ToString(hash).Replace("-", "").ToUpperInvariant();
                return $"PLAB-{hex.Substring(0, 4)}-{hex.Substring(4, 4)}-{hex.Substring(8, 4)}";
            }
        }

        private static string GetWmiPropertyOrDefault(string table, string property, string fallback)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher($"SELECT {property} FROM {table}");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var val = obj[property]?.ToString();
                    if (!string.IsNullOrWhiteSpace(val)) return val.Trim();
                }
            }
            catch { }
            return fallback;
        }
    }
}
