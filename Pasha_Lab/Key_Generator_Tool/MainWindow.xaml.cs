using System;
using System.Security.Cryptography;
using System.Text;
using System.Windows;

namespace PashaLab_KeyGen
{
    public partial class MainWindow : Window
    {
        private static readonly byte[] MasterSalt = Encoding.UTF8.GetBytes("PashaLab_MasterLicensingSalt_2026!#$@%^&*");

        public MainWindow()
        {
            InitializeComponent();
        }

        private void BtnPaste_Click(object sender, RoutedEventArgs e)
        {
            if (Clipboard.ContainsText())
            {
                TxtClientMachineId.Text = Clipboard.GetText().Trim();
            }
        }

        private void BtnGenerate_Click(object sender, RoutedEventArgs e)
        {
            string machineId = TxtClientMachineId.Text.Trim();
            if (string.IsNullOrWhiteSpace(machineId))
            {
                MessageBox.Show("Please enter or paste the client's Machine ID.", "Machine ID Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string edition = "PashaLabPro";
            if (CmbEdition?.SelectedItem is System.Windows.Controls.ComboBoxItem item && item.Tag is string tag)
                edition = tag;

            string cleanId = machineId.ToUpperInvariant();
            string payload = $"{cleanId}|LIFETIME|{edition.ToUpperInvariant()}";

            using var hmac = new HMACSHA256(MasterSalt);
            byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            string hex = BitConverter.ToString(hash).Replace("-", "").ToUpperInvariant();

            string key = $"ACT-{hex.Substring(0, 4)}-{hex.Substring(4, 4)}-{hex.Substring(8, 4)}-{hex.Substring(12, 4)}";
            TxtOutputKey.Text = key;
        }

        private void BtnCopyKey_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtOutputKey.Text))
            {
                MessageBox.Show("Generate an activation key first.", "No Key", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Clipboard.SetText(TxtOutputKey.Text);
            MessageBox.Show($"Activation Key copied to clipboard:\n\n{TxtOutputKey.Text}\n\nYou can now paste it into WhatsApp to send to the client.", "Copied", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}