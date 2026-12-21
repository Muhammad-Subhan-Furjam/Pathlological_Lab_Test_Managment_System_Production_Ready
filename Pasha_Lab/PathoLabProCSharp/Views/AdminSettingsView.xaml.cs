using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Models;
using PathoLabProCSharp.Services;

namespace PathoLabProCSharp.Views
{
    public partial class AdminSettingsView : UserControl
    {
        private readonly AuthService _authService = new();

        public AdminSettingsView()
        {
            InitializeComponent();
            LoadLabSettings();
            LoadUsers();

            TxtHistoryStartDate.Text = DateTime.Now.ToString("yyyy-MM-01");
            TxtHistoryEndDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
        }

        #region Sub-Tabs Navigation

        private void BtnTabGeneral_Click(object sender, RoutedEventArgs e)
        {
            PnlGeneralSettings.Visibility = Visibility.Visible;
            PnlDataRetention.Visibility = Visibility.Collapsed;

            var primaryStyle = (Style)FindResource("PrimaryBtn");
            var secondaryStyle = (Style)FindResource("SecondaryBtn");
            BtnTabGeneralSettings.Style = primaryStyle;
            BtnTabDataRetention.Style = secondaryStyle;
        }

        private void BtnTabDataRetention_Click(object sender, RoutedEventArgs e)
        {
            PnlGeneralSettings.Visibility = Visibility.Collapsed;
            PnlDataRetention.Visibility = Visibility.Visible;

            var primaryStyle = (Style)FindResource("PrimaryBtn");
            var secondaryStyle = (Style)FindResource("SecondaryBtn");
            BtnTabGeneralSettings.Style = secondaryStyle;
            BtnTabDataRetention.Style = primaryStyle;

            LoadHistoryPreview();
        }

        #endregion

        #region Lab Profile Settings

        private void LoadLabSettings()
        {
            using var db = new PathoLabDbContext();
            var settings = db.LabSettings.FirstOrDefault() ?? new LabSettings();
            TxtLabName.Text = settings.LabName;
            TxtSubtitle.Text = settings.Subtitle;
            TxtPhone.Text = settings.Phone;
            TxtAddress.Text = settings.Address;
            TxtConsultantName.Text = settings.ConsultantName;
            TxtConsultantDegrees.Text = settings.ConsultantDegrees;
        }

        private void NumericOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"^[0-9]+$");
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

        private void BtnSaveLab_Click(object sender, RoutedEventArgs e)
        {
            if (!AuthService.IsAdmin)
            {
                MessageBox.Show("Only Administrator can modify lab settings.", "Permission Denied", MessageBoxButton.OK, MessageBoxImage.Stop);
                return;
            }

            string phone = TxtPhone.Text.Trim();
            string address = TxtAddress.Text.Trim();

            string cleanDigits = new string(phone.Where(char.IsDigit).ToArray());
            if (string.IsNullOrWhiteSpace(phone) || cleanDigits.Length != 11)
            {
                MessageBox.Show("Official Phone Number must be exactly 11 digits in the format XXXX-XXXXXXX (e.g., 0300-1234567).", "Validation Notice", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(address))
            {
                MessageBox.Show("Laboratory Address cannot be empty.", "Validation Notice", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using var db = new PathoLabDbContext();
            var settings = db.LabSettings.FirstOrDefault();
            if (settings == null)
            {
                settings = new LabSettings();
                db.LabSettings.Add(settings);
            }

            settings.Phone = phone;
            settings.Address = address;

            db.SaveChanges();

            MessageBox.Show("Laboratory Phone and Address updated successfully.", "Saved", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        #endregion

        #region User Accounts

        private bool _isNewPasswordRevealed = false;

        private void BtnToggleNewPassword_Click(object sender, RoutedEventArgs e)
        {
            _isNewPasswordRevealed = !_isNewPasswordRevealed;
            if (_isNewPasswordRevealed)
            {
                TxtNewPasswordVisible.Text = TxtNewPassword.Password;
                TxtNewPasswordVisible.Visibility = Visibility.Visible;
                TxtNewPassword.Visibility = Visibility.Collapsed;
                IconNewPasswordToggle.Data = (Geometry)FindResource("IconEyeSlash");
                IconNewPasswordToggle.Fill = (Brush)FindResource("AccentBlue");
                BtnToggleNewPassword.ToolTip = "Hide Password";
                TxtNewPasswordVisible.Focus();
                TxtNewPasswordVisible.CaretIndex = TxtNewPasswordVisible.Text.Length;
            }
            else
            {
                TxtNewPassword.Password = TxtNewPasswordVisible.Text;
                TxtNewPassword.Visibility = Visibility.Visible;
                TxtNewPasswordVisible.Visibility = Visibility.Collapsed;
                IconNewPasswordToggle.Data = (Geometry)FindResource("IconEyeNormal");
                IconNewPasswordToggle.Fill = (Brush)FindResource("TextMuted");
                BtnToggleNewPassword.ToolTip = "Show Password";
                TxtNewPassword.Focus();
            }
        }

        private void TxtNewPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (!_isNewPasswordRevealed && TxtNewPasswordVisible != null)
            {
                TxtNewPasswordVisible.Text = TxtNewPassword.Password;
            }
        }

        private void TxtNewPasswordVisible_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isNewPasswordRevealed && TxtNewPassword != null)
            {
                TxtNewPassword.Password = TxtNewPasswordVisible.Text;
            }
        }

        private void LoadUsers()
        {
            GridUsers.ItemsSource = _authService.GetAllUsers();
        }

        private void BtnAddUser_Click(object sender, RoutedEventArgs e)
        {
            if (!AuthService.IsAdmin)
            {
                MessageBox.Show("Only Administrator can create user accounts.", "Permission Denied", MessageBoxButton.OK, MessageBoxImage.Stop);
                return;
            }

            string username = TxtNewUsername.Text.Trim();
            string password = (_isNewPasswordRevealed ? TxtNewPasswordVisible.Text : TxtNewPassword.Password).Trim();
            string fullName = TxtNewFullName.Text.Trim();
            string role = (CmbNewRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "employee";

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(fullName))
            {
                MessageBox.Show("All fields are required to create a user account.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var (success, message) = _authService.CreateUser(username, password, role, fullName);
            if (success)
            {
                MessageBox.Show(message, "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                TxtNewUsername.Clear();
                TxtNewPassword.Clear();
                TxtNewPasswordVisible.Clear();
                TxtNewFullName.Clear();
                if (_isNewPasswordRevealed)
                {
                    _isNewPasswordRevealed = false;
                    TxtNewPassword.Visibility = Visibility.Visible;
                    TxtNewPasswordVisible.Visibility = Visibility.Collapsed;
                    IconNewPasswordToggle.Data = (Geometry)FindResource("IconEyeNormal");
                    IconNewPasswordToggle.Fill = (Brush)FindResource("TextMuted");
                    BtnToggleNewPassword.ToolTip = "Show Password";
                }
                LoadUsers();
            }
            else
            {
                MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnDeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if (!AuthService.IsAdmin)
            {
                MessageBox.Show("Only Administrator can delete user accounts.", "Permission Denied", MessageBoxButton.OK, MessageBoxImage.Stop);
                return;
            }

            if (sender is Button btn && btn.Tag is User user)
            {
                var res = MessageBox.Show($"Are you sure you want to delete user account '{user.Username}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res == MessageBoxResult.Yes)
                {
                    _authService.DeleteUser(user.Id);
                    LoadUsers();
                }
            }
        }

        #endregion

        #region History & Simple Date Filter (Matching Export Module)

        private void CmbHistoryFilterType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PnlHistoryCustomDate == null) return;
            string mode = (CmbHistoryFilterType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            PnlHistoryCustomDate.Visibility = mode.Contains("Custom") ? Visibility.Visible : Visibility.Collapsed;
            LoadHistoryPreview();
        }

        private (string mode, string? sDate, string? eDate) GetHistoryFilterParams()
        {
            string modeText = (CmbHistoryFilterType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            if (modeText.Contains("Day"))
            {
                return ("day", null, null);
            }
            if (modeText.Contains("Month"))
            {
                return ("month", null, null);
            }
            if (modeText.Contains("Year"))
            {
                return ("year", null, null);
            }
            if (modeText.Contains("Custom"))
            {
                return ("custom", TxtHistoryStartDate.Text.Trim(), TxtHistoryEndDate.Text.Trim());
            }

            return ("all", null, null);
        }

        private void BtnHistoryPreview_Click(object sender, RoutedEventArgs e)
        {
            LoadHistoryPreview();
        }

        private void LoadHistoryPreview()
        {
            var (mode, sDate, eDate) = GetHistoryFilterParams();

            using var db = new PathoLabDbContext();
            var query = db.TestOrders.Include(o => o.Patient).AsQueryable();

            DateTime localToday = DateTime.Today;

            if (mode == "day")
            {
                DateTime startUtc = localToday.ToUniversalTime();
                DateTime endUtc = localToday.AddDays(1).ToUniversalTime();
                query = query.Where(o => o.CreatedAt >= startUtc && o.CreatedAt < endUtc);
            }
            else if (mode == "month")
            {
                DateTime localMonthStart = new DateTime(localToday.Year, localToday.Month, 1);
                DateTime localMonthEnd = localMonthStart.AddMonths(1);
                DateTime startUtc = localMonthStart.ToUniversalTime();
                DateTime endUtc = localMonthEnd.ToUniversalTime();
                query = query.Where(o => o.CreatedAt >= startUtc && o.CreatedAt < endUtc);
            }
            else if (mode == "year")
            {
                DateTime localYearStart = new DateTime(localToday.Year, 1, 1);
                DateTime localYearEnd = localYearStart.AddYears(1);
                DateTime startUtc = localYearStart.ToUniversalTime();
                DateTime endUtc = localYearEnd.ToUniversalTime();
                query = query.Where(o => o.CreatedAt >= startUtc && o.CreatedAt < endUtc);
            }
            else if (mode == "custom" && DateTime.TryParse(sDate, out DateTime startDate) && DateTime.TryParse(eDate, out DateTime endDate))
            {
                DateTime startUtc = startDate.Date.ToUniversalTime();
                DateTime endUtc = endDate.Date.AddDays(1).ToUniversalTime();
                query = query.Where(o => o.CreatedAt >= startUtc && o.CreatedAt < endUtc);
            }

            var orders = query.OrderByDescending(o => o.Id).ToList();

            var items = orders.Select(o => new HistoryRecordItem
            {
                Id = o.Id,
                PatientId = o.PatientId,
                PatientNo = o.Patient != null ? o.Patient.PatientNo : "-",
                Name = o.Patient != null ? o.Patient.Name : "-",
                Cnic = o.Patient != null ? o.Patient.Cnic : "-",
                Phone = o.Patient != null ? o.Patient.Phone : "-",
                OrderNo = o.OrderNo,
                SamplingDate = o.SamplingDate ?? "-",
                ReportDate = o.ReportDate ?? "-",
                NetTotal = o.NetTotal,
                CreatedAt = o.CreatedAt.ToLocalTime()
            }).ToList();

            GridHistoryPreview.ItemsSource = items;
        }

        private void BtnDeleteHistory_Click(object sender, RoutedEventArgs e)
        {
            if (!AuthService.IsAdmin)
            {
                MessageBox.Show("Only Administrator can delete records.", "Permission Denied", MessageBoxButton.OK, MessageBoxImage.Stop);
                return;
            }

            if (GridHistoryPreview.ItemsSource is not List<HistoryRecordItem> items || items.Count == 0)
            {
                MessageBox.Show("No records found to delete for the selected date filter.", "No Records", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"Are you sure you want to permanently delete these {items.Count} filtered record(s)?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                using var db = new PathoLabDbContext();
                using var transaction = db.Database.BeginTransaction();

                var orderIds = items.Select(i => i.Id).ToList();

                // 1. Delete associated results
                var resultsToDelete = db.TestResults.Where(r => orderIds.Contains(r.OrderId)).ToList();
                if (resultsToDelete.Any())
                {
                    db.TestResults.RemoveRange(resultsToDelete);
                }

                // 2. Delete the test orders
                var ordersToDelete = db.TestOrders.Where(o => orderIds.Contains(o.Id)).ToList();
                if (ordersToDelete.Any())
                {
                    db.TestOrders.RemoveRange(ordersToDelete);
                    db.SaveChanges();
                }

                // 3. Clean up orphaned patients who now have 0 orders
                var remainingPatientIds = db.TestOrders.Select(o => o.PatientId).Distinct().ToHashSet();
                var orphanedPatients = db.Patients
                    .Where(p => !remainingPatientIds.Contains(p.Id))
                    .ToList();

                if (orphanedPatients.Any())
                {
                    db.Patients.RemoveRange(orphanedPatients);
                    db.SaveChanges();
                }

                transaction.Commit();

                MessageBox.Show($"{items.Count} record(s) deleted successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadHistoryPreview();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error deleting records: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion
    }

    public class HistoryRecordItem
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public string PatientNo { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Cnic { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string OrderNo { get; set; } = string.Empty;
        public string SamplingDate { get; set; } = string.Empty;
        public string ReportDate { get; set; } = string.Empty;
        public double NetTotal { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
