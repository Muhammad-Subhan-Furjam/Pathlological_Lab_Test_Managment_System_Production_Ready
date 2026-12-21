using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using PathoLabProCSharp.Models;
using PathoLabProCSharp.Services;

namespace PathoLabProCSharp.Views
{
    public partial class MainWindow : Window
    {
        private PatientView _patientView = null!;
        private TestEntryView _testEntryView = null!;
        private GenerateReceiptView _receiptView = null!;
        private ExcelExportView _excelExportView = null!;
        private AdminTestManagerView? _adminTestView;
        private AdminSettingsView? _adminSettingsView;
        private bool _isLoggingOut = false;

        private readonly List<int> _navHistory = new();
        private int _currentHistoryIndex = -1;

        public MainWindow()
        {
            InitializeComponent();
            InitViews();

            Closed += (s, e) =>
            {
                if (!_isLoggingOut)
                {
                    Application.Current.Shutdown();
                }
            };
        }

        private void InitViews()
        {
            var user = AuthService.CurrentUser;
            if (user != null)
            {
                TxtUserBadge.Text = $"👤 {user.FullName} ({user.Role.ToUpper()})";
            }

            _patientView = new PatientView();
            _testEntryView = new TestEntryView();
            _receiptView = new GenerateReceiptView();
            _excelExportView = new ExcelExportView();

            _patientView.PatientSelectedForTest += OnPatientSelectedForTest;
            _patientView.OrderSelectedForEdit += OnOrderSelectedForEdit;

            if (AuthService.IsAdmin)
            {
                _adminTestView = new AdminTestManagerView();
                _adminTestView.TemplatesChanged += () =>
                {
                    _testEntryView.ReloadTemplates();
                };
                _adminSettingsView = new AdminSettingsView();
                BtnNavAdminTests.Visibility = Visibility.Visible;
                BtnNavAdminSettings.Visibility = Visibility.Visible;
            }

            SwitchPage(0);
        }

        private void OnPatientSelectedForTest(Patient patient)
        {
            _testEntryView.ReloadTemplates();
            _testEntryView.SetPatient(patient);
            SwitchPage(1);
        }

        private void OnOrderSelectedForEdit(TestOrder order, Patient patient)
        {
            _testEntryView.ReloadTemplates();
            _testEntryView.LoadExistingOrder(order, patient);
            SwitchPage(1);
        }

        private void Nav_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int pageIdx))
            {
                SwitchPage(pageIdx);
            }
        }

        private void BtnNavGenerateReceipt_Click(object sender, RoutedEventArgs e)
        {
            SwitchPage(5);
        }

        private void UpdateNavButtons()
        {
            if (BtnNavBack != null)
            {
                BtnNavBack.IsEnabled = _currentHistoryIndex > 0;
                BtnNavBack.Opacity = BtnNavBack.IsEnabled ? 1.0 : 0.4;
            }
            if (BtnNavForward != null)
            {
                BtnNavForward.IsEnabled = _currentHistoryIndex < _navHistory.Count - 1;
                BtnNavForward.Opacity = BtnNavForward.IsEnabled ? 1.0 : 0.4;
            }
        }

        private void BtnNavBack_Click(object sender, RoutedEventArgs e)
        {
            if (_currentHistoryIndex > 0)
            {
                _currentHistoryIndex--;
                SwitchPage(_navHistory[_currentHistoryIndex], isHistoryNav: true);
            }
        }

        private void BtnNavForward_Click(object sender, RoutedEventArgs e)
        {
            if (_currentHistoryIndex < _navHistory.Count - 1)
            {
                _currentHistoryIndex++;
                SwitchPage(_navHistory[_currentHistoryIndex], isHistoryNav: true);
            }
        }

        public void SwitchPage(int index, bool isHistoryNav = false)
        {
            if (!isHistoryNav)
            {
                if (_currentHistoryIndex >= 0 && _currentHistoryIndex < _navHistory.Count - 1)
                {
                    _navHistory.RemoveRange(_currentHistoryIndex + 1, _navHistory.Count - (_currentHistoryIndex + 1));
                }

                if (_navHistory.Count == 0 || _navHistory[_currentHistoryIndex] != index)
                {
                    _navHistory.Add(index);
                    _currentHistoryIndex = _navHistory.Count - 1;
                }
            }

            UpdateNavButtons();

            var primaryStyle = (Style)FindResource("PrimaryBtn");
            var secondaryStyle = (Style)FindResource("SecondaryBtn");

            if (BtnNavPatients != null) BtnNavPatients.Style = index == 0 ? primaryStyle : secondaryStyle;
            if (BtnNavTestEntry != null) BtnNavTestEntry.Style = index == 1 ? primaryStyle : secondaryStyle;
            if (BtnNavExcelExport != null) BtnNavExcelExport.Style = index == 2 ? primaryStyle : secondaryStyle;
            if (BtnNavAdminTests != null) BtnNavAdminTests.Style = index == 3 ? primaryStyle : secondaryStyle;
            if (BtnNavAdminSettings != null) BtnNavAdminSettings.Style = index == 4 ? primaryStyle : secondaryStyle;
            if (BtnNavGenerateReceipt != null) BtnNavGenerateReceipt.Style = index == 5 ? primaryStyle : secondaryStyle;

            switch (index)
            {
                case 0:
                    MainContentFrame.Content = _patientView;
                    TxtHeaderTitle.Text = "Patients Registry Directory";
                    _patientView.LoadPatients();
                    break;
                case 1:
                    _testEntryView.ReloadTemplates();
                    MainContentFrame.Content = _testEntryView;
                    TxtHeaderTitle.Text = "New Test Order";
                    break;
                case 2:
                    MainContentFrame.Content = _excelExportView;
                    TxtHeaderTitle.Text = "Excel Data Exporter & Date Filter";
                    break;
                case 3:
                    if (_adminTestView != null)
                    {
                        MainContentFrame.Content = _adminTestView;
                        TxtHeaderTitle.Text = "Custom Test & Parameter Builder";
                    }
                    break;
                case 4:
                    if (_adminSettingsView != null)
                    {
                        MainContentFrame.Content = _adminSettingsView;
                        TxtHeaderTitle.Text = "Laboratory Profile & Branding Settings";
                    }
                    break;
                case 5:
                    _receiptView.LoadOrderFromTestEntry(_testEntryView);
                    MainContentFrame.Content = _receiptView;
                    TxtHeaderTitle.Text = "Official Cash Receipt & Billing Desk";
                    break;
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            _isLoggingOut = true;
            new AuthService().Logout();
            var loginWin = new LoginWindow();
            Application.Current.MainWindow = loginWin;
            loginWin.Show();
            Close();
        }
    }
}
