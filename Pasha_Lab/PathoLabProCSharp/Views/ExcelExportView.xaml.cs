using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Services;

namespace PathoLabProCSharp.Views
{
    public partial class ExcelExportView : UserControl
    {
        private readonly ExcelExportService _excelService = new();

        public ExcelExportView()
        {
            InitializeComponent();
            TxtStartDate.Text = DateTime.Now.ToString("yyyy-MM-01");
            TxtEndDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
            LoadPreview();
        }

        private void CmbFilterType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PnlCustomDate == null) return;
            string mode = (CmbFilterType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            PnlCustomDate.Visibility = mode.Contains("Custom") ? Visibility.Visible : Visibility.Collapsed;
            LoadPreview();
        }

        private (string mode, string? selDate, string? sDate, string? eDate) GetFilterParams()
        {
            string modeText = (CmbFilterType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            if (modeText.Contains("Day"))
            {
                return ("day", DateTime.Now.ToString("yyyy-MM-dd"), null, null);
            }
            if (modeText.Contains("Month"))
            {
                return ("month", DateTime.Now.ToString("yyyy-MM"), null, null);
            }
            if (modeText.Contains("Year"))
            {
                return ("year", DateTime.Now.ToString("yyyy"), null, null);
            }
            if (modeText.Contains("Custom"))
            {
                return ("custom", null, TxtStartDate.Text.Trim(), TxtEndDate.Text.Trim());
            }

            return ("all", null, null, null);
        }

        private void LoadPreview()
        {
            var (mode, selDate, sDate, eDate) = GetFilterParams();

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

            var items = orders.Select(o => new
            {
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

            GridPreview.ItemsSource = items;
        }

        private void BtnPreview_Click(object sender, RoutedEventArgs e)
        {
            LoadPreview();
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            var (mode, selDate, sDate, eDate) = GetFilterParams();

            var dialog = new SaveFileDialog
            {
                FileName = $"Patient_Data_Export_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx",
                Filter = "Excel Files (*.xlsx)|*.xlsx"
            };

            if (dialog.ShowDialog() == true)
            {
                string path = _excelService.ExportPatientDataToExcel(mode, selDate, sDate, eDate, dialog.FileName);
                MessageBox.Show($"Patient data exported successfully to:\n{path}", "Export Complete", MessageBoxButton.OK, MessageBoxImage.Information);

                try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch { }
            }
        }
    }
}
