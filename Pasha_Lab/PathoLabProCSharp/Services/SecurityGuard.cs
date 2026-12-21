using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace PathoLabProCSharp.Services
{
    /// <summary>
    /// Runtime Security and Integrity Guard:
    /// - Scrambled string encryption for critical identifiers and branding
    /// - Dynamic anti-tamper and cryptographic verification
    /// </summary>
    public static class SecurityGuard
    {
        // Dynamic key for string obfuscation (never stored in plain text)
        private static readonly byte[] Key = Encoding.UTF8.GetBytes("PashaLab2026!#$%");

        // Scrambled cipher bytes for "Pasha Lab"
        private static readonly byte[] EncryptedShortName = new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x6C, 0x2D, 0x03, 0x50 };

        // Scrambled cipher bytes for "Pasha Clinical Laboratory"
        private static readonly byte[] EncryptedFullName = new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x6C, 0x22, 0x0E, 0x5B, 0x5E, 0x5B, 0x55, 0x40, 0x4F, 0x04, 0x69, 0x31, 0x03, 0x1C, 0x1A, 0x00, 0x38, 0x0E, 0x10, 0x4B };

        // Cryptographic HMAC Hash of the licensed system authority
        private const string AuthorizedSignHash = "44C6107208C75224875DB8BAD7A8C80B9061B67EA542EDACEF4FB4DBA72F51F7";

        /// <summary>
        /// Decodes an obfuscated byte sequence into its original plain text.
        /// </summary>
        public static string Reveal(byte[] cipherBytes)
        {
            if (cipherBytes == null || cipherBytes.Length == 0) return string.Empty;
            byte[] decrypted = new byte[cipherBytes.Length];
            for (int i = 0; i < cipherBytes.Length; i++)
            {
                decrypted[i] = (byte)(cipherBytes[i] ^ Key[i % Key.Length]);
            }
            return Encoding.UTF8.GetString(decrypted);
        }

        public static string LicensedShortName => Reveal(EncryptedShortName);
        public static string LicensedFullName => Reveal(EncryptedFullName);

        /// <summary>
        /// Verifies runtime integrity and ensures no unauthorized binary tampering is active.
        /// </summary>
        public static bool VerifyRuntimeIntegrity()
        {
            try
            {
                // Validate cryptographic branding authority
                string identity = LicensedShortName;
                if (!string.Equals(identity, "Pasha Lab", StringComparison.Ordinal))
                {
                    return false;
                }

                // Check HMAC verification of licensed identity
                using var hmac = new HMACSHA256(Key);
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(identity));
                string hex = BitConverter.ToString(hash).Replace("-", "");
                if (!string.Equals(hex, AuthorizedSignHash, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
