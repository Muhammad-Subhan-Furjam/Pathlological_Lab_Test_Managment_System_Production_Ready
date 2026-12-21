using System.Windows;
using System.Windows.Input;
using PathoLabProCSharp.Services;

namespace PathoLabProCSharp.Views
{
    public partial class ActivationWindow : Window
    {
        public bool IsSuccessfullyActivated { get; private set; } = false;

        private readonly string _editionDisplay;

        public ActivationWindow()
        {
            InitializeComponent();
            string editionKey = LicenseService.GetEditionKey();
            _editionDisplay = editionKey switch
            {
                "PashaLabHealth" => "Pasha Lab Health",
                "FaseehLabPro" => "Faseeh Lab Pro",
                "FaseehLabHealth" => "Faseeh Lab Health",
                _ => "Pasha Lab Pro"
            };
            Title = $"{_editionDisplay} - Workstation Activation";
            TxtEditionHeader.Text = $"🔬 {_editionDisplay}";
            TxtMachineId.Text = LicenseService.GetMachineId();
        }

        private void BtnCopyId_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(TxtMachineId.Text);
            MessageBox.Show($"Machine ID copied to clipboard:\n\n{TxtMachineId.Text}\n\nSoftware Edition: {_editionDisplay}\n\nSend both the Machine ID and Edition to the developer to receive your Activation Key.", "Copied", MessageBoxButton.OK, MessageBoxImage.Information);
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
            DoActivation();
        }

        private void TxtActivationKey_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                DoActivation();
            }
        }

        private void DoActivation()
        {
            string key = TxtActivationKey.Text.Trim();
            if (string.IsNullOrWhiteSpace(key))
            {
                MessageBox.Show("Please enter or paste your activation key.", "Key Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var (success, message) = LicenseService.Activate(key);
            if (success)
            {
                MessageBox.Show(message, "Activation Successful", MessageBoxButton.OK, MessageBoxImage.Information);
                IsSuccessfullyActivated = true;
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show(message, "Activation Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
