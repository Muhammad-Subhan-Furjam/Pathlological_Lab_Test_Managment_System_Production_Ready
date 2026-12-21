using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PathoLabProCSharp.Models;
using PathoLabProCSharp.Services;

namespace PathoLabProCSharp.Views
{
    public partial class PatientView : UserControl
    {
        private readonly PatientService _patientService = new();
        public event Action<Patient>? PatientSelectedForTest;
        public event Action<TestOrder, Patient>? OrderSelectedForEdit;

        public PatientView()
        {
            InitializeComponent();
            GenerateNewPatientId();
            LoadPatients();
        }

        private void NumericOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"^[0-9]+$");
        }

        private void NumericHyphen_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"^[0-9\-]+$");
        }

        private void AlphaOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"^[a-zA-Z\s./]+$");
        }

        private bool _isFormattingCnic = false;
        private void TxtCnic_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isFormattingCnic || TxtCnic == null) return;
            _isFormattingCnic = true;

            try
            {
                string rawDigits = new string(TxtCnic.Text.Where(char.IsDigit).Take(13).ToArray());
                string formatted;

                if (rawDigits.Length <= 5)
                {
                    formatted = rawDigits;
                }
                else if (rawDigits.Length <= 12)
                {
                    formatted = $"{rawDigits.Substring(0, 5)}-{rawDigits.Substring(5)}";
                }
                else
                {
                    formatted = $"{rawDigits.Substring(0, 5)}-{rawDigits.Substring(5, 7)}-{rawDigits.Substring(12)}";
                }

                if (TxtCnic.Text != formatted)
                {
                    TxtCnic.Text = formatted;
                    TxtCnic.SelectionStart = formatted.Length;
                }
            }
            finally
            {
                _isFormattingCnic = false;
            }
        }

        private bool _isFormattingPhone = false;
        private void TxtPhone_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isFormattingPhone || TxtPhone == null) return;
            _isFormattingPhone = true;

            try
            {
                string rawDigits = new string(TxtPhone.Text.Where(char.IsDigit).Take(11).ToArray());
                string formatted;

                if (rawDigits.Length <= 4)
                {
                    formatted = rawDigits;
                }
                else
                {
                    formatted = $"{rawDigits.Substring(0, 4)}-{rawDigits.Substring(4)}";
                }

                if (TxtPhone.Text != formatted)
                {
                    TxtPhone.Text = formatted;
                    TxtPhone.SelectionStart = formatted.Length;
                }
            }
            finally
            {
                _isFormattingPhone = false;
            }
        }

        private void GenerateNewPatientId()
        {
            TxtPatientNo.Text = _patientService.GenerateNewPatientId();
        }

        public void LoadPatients(string search = "")
        {
            GridPatients.ItemsSource = _patientService.GetPatientDirectoryItems(search);
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            string pNo = TxtPatientNo.Text.Trim();
            string name = TxtName.Text.Trim();
            string cnic = TxtCnic.Text.Trim();
            string phone = TxtPhone.Text.Trim();
            string age = TxtAge.Text.Trim();
            string gender = (CmbGender.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Male";
            string mrNo = TxtMrNo.Text.Trim();
            string relation = TxtRelation.Text.Trim();

            var (success, message, patient) = _patientService.RegisterPatient(pNo, name, cnic, phone, age, gender, mrNo, relation);

            if (success)
            {
                MessageBox.Show(message, "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                BtnClear_Click(sender, e);
                LoadPatients(TxtSearch?.Text ?? "");
            }
            else
            {
                MessageBox.Show(message, "Patient Validation Notice", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            GenerateNewPatientId();
            TxtName.Clear();
            TxtCnic.Clear();
            TxtPhone.Clear();
            TxtAge.Clear();
            TxtMrNo.Clear();
            TxtRelation.Clear();
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtSearchPlaceholder != null)
            {
                TxtSearchPlaceholder.Visibility = string.IsNullOrWhiteSpace(TxtSearch.Text) ? Visibility.Visible : Visibility.Collapsed;
            }
            LoadPatients(TxtSearch.Text);
        }

        private void BtnNewOrder_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                Patient? patient = btn.Tag as Patient ?? (btn.Tag as PatientDirectoryItem)?.Patient;
                if (patient != null)
                {
                    PatientSelectedForTest?.Invoke(patient);
                }
            }
        }

        private void BtnViewHistory_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                Patient? patient = btn.Tag as Patient ?? (btn.Tag as PatientDirectoryItem)?.Patient;
                if (patient != null)
                {
                    var historyWin = new PatientHistoryWindow(patient)
                    {
                        Owner = Window.GetWindow(this)
                    };

                    historyWin.NewOrderRequested += p =>
                    {
                        PatientSelectedForTest?.Invoke(p);
                    };

                    historyWin.OrderSelectedForEdit += (order, p) =>
                    {
                        OrderSelectedForEdit?.Invoke(order, p);
                    };

                    historyWin.ShowDialog();
                    LoadPatients(TxtSearch?.Text ?? ""); // Refresh status badge in real-time after closing records/editing
                }
            }
        }

        private void BtnDeletePatient_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                Patient? patient = btn.Tag as Patient ?? (btn.Tag as PatientDirectoryItem)?.Patient;
                if (patient != null)
                {
                    var result = MessageBox.Show(
                        $"Are you sure you want to permanently delete patient '{patient.Name}' (ID: {patient.PatientNo})?\n\nWarning: This will also delete all associated test orders and history records.",
                        "Confirm Patient Deletion",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result == MessageBoxResult.Yes)
                    {
                        var (success, msg) = _patientService.DeletePatient(patient.Id);
                        if (success)
                        {
                            MessageBox.Show(msg, "Patient Deleted", MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadPatients(TxtSearch?.Text ?? "");
                        }
                        else
                        {
                            MessageBox.Show(msg, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }
    }
}
