using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Models;
using PathoLabProCSharp.Services;

namespace PathoLabProCSharp.Views
{
    public class PatientOrderViewModel
    {
        public TestOrder Order { get; set; } = null!;
        public string OrderNo => Order.OrderNo;
        public string SamplingDate => Order.SamplingDate ?? "-";

        public bool IsPending { get; set; }
        public string ReportDateDisplay { get; set; } = "Pending";

        public string ReportBadgeBg => IsPending ? "#FEF3C7" : "#DCFCE7";
        public string ReportBadgeBorder => IsPending ? "#F59E0B" : "#22C55E";
        public string ReportBadgeFg => IsPending ? "#B45309" : "#15803D";
        public string ReportBadgeText => IsPending ? "⏳ Pending" : ReportDateDisplay;

        public double NetTotal => Order.NetTotal;
        public double PaidAmount => Order.PaidAmount;
        public double BalanceDue => Order.BalanceDue;
        public bool IsPaid => Order.BalanceDue <= 0;

        public string PaymentBadgeBg => IsPaid ? "#DCFCE7" : "#FEE2E2";
        public string PaymentBadgeBorder => IsPaid ? "#22C55E" : "#EF4444";
        public string PaymentBadgeFg => IsPaid ? "#15803D" : "#B91C1C";
        public string PaymentBadgeText => IsPaid ? "✅ PAID" : $"⚠️ DUE: PKR {BalanceDue:N0}";

        public bool HasResults { get; set; }
        public string StatusBadgeBg => HasResults ? "#E0F2FE" : "#F3F4F6";
        public string StatusBadgeBorder => HasResults ? "#0284C7" : "#CBD5E1";
        public string StatusBadgeFg => HasResults ? "#0369A1" : "#475569";
        public string StatusBadgeText => HasResults ? "✅ Ready" : "⏳ In Progress";

        public string TestsSummary { get; set; } = "";
    }

    public class OrderParamPreviewModel
    {
        public string TestName { get; set; } = "";
        public string ParamName { get; set; } = "";
        public string ResultValue { get; set; } = "";
        public string DisplayResult => string.IsNullOrWhiteSpace(ResultValue) ? "[Awaiting Result]" : ResultValue;
        public string ResultColor => string.IsNullOrWhiteSpace(ResultValue) ? "#94A3B8" : "#0F172A";
        public string Unit { get; set; } = "";
        public string NormalRange { get; set; } = "";
        public string Flag { get; set; } = "-";
        public string FlagColor
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Flag) || Flag == "-") return "#64748B";
                if (Flag.Equals("High", StringComparison.OrdinalIgnoreCase)) return "#DC2626";
                if (Flag.Equals("Low", StringComparison.OrdinalIgnoreCase)) return "#2563EB";
                if (Flag.Equals("Normal", StringComparison.OrdinalIgnoreCase)) return "#16A34A";
                return "#B45309";
            }
        }
        public string FlagBg
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Flag) || Flag == "-") return "#F8FAFC";
                if (Flag.Equals("High", StringComparison.OrdinalIgnoreCase)) return "#FEE2E2";
                if (Flag.Equals("Low", StringComparison.OrdinalIgnoreCase)) return "#DBEAFE";
                if (Flag.Equals("Normal", StringComparison.OrdinalIgnoreCase)) return "#DCFCE7";
                return "#FEF3C7";
            }
        }
        public string FlagBorder
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Flag) || Flag == "-") return "#E2E8F0";
                if (Flag.Equals("High", StringComparison.OrdinalIgnoreCase)) return "#EF4444";
                if (Flag.Equals("Low", StringComparison.OrdinalIgnoreCase)) return "#3B82F6";
                if (Flag.Equals("Normal", StringComparison.OrdinalIgnoreCase)) return "#22C55E";
                return "#F59E0B";
            }
        }
    }

    public partial class PatientHistoryWindow : Window
    {
        private readonly Patient _patient;
        private readonly PdfReportService _pdfService = new();
        public event Action<TestOrder, Patient>? OrderSelectedForEdit;
        public event Action<Patient>? NewOrderRequested;

        public PatientHistoryWindow(Patient patient)
        {
            InitializeComponent();
            _patient = patient;
            TxtPatientHeader.Text = $"👤 Patient Records: {_patient.Name}";
            string relPart = string.IsNullOrWhiteSpace(_patient.RelationName) ? "" : $" | S/O, D/O, W/O: {_patient.RelationName}";
            TxtPatientDetails.Text = $"Patient ID: {_patient.PatientNo} | CNIC: {_patient.Cnic} | Phone: {_patient.Phone} | Age/Gender: {_patient.Age} / {_patient.Gender}{relPart}";
            LoadOrders();
        }

        private void LoadOrders()
        {
            using var db = new PathoLabDbContext();
            var orders = db.TestOrders
                .Include(o => o.Results)
                .Where(o => o.PatientId == _patient.Id)
                .OrderByDescending(o => o.Id)
                .ToList();

            var allTemplateIds = orders.SelectMany(o => o.Results.Select(r => r.TemplateId)).Distinct().ToList();
            var templatesMap = db.TestTemplates.Where(t => allTemplateIds.Contains(t.Id)).ToDictionary(t => t.Id, t => t.TestName);

            var viewModels = new List<PatientOrderViewModel>();

            foreach (var o in orders)
            {
                bool hasValues = o.Results.Any(r => !string.IsNullOrWhiteSpace(r.ResultValue));
                bool isPending = string.IsNullOrWhiteSpace(o.ReportDate) 
                    || o.ReportDate.Equals("Pending", StringComparison.OrdinalIgnoreCase) 
                    || (!hasValues && o.ReportDate == o.SamplingDate);

                string displayReportDate = isPending ? "Pending" : o.ReportDate!;

                var testNames = o.Results
                    .Select(r => templatesMap.TryGetValue(r.TemplateId, out var tn) ? PdfReportService.CleanTestName(tn) : PdfReportService.CleanTestName(r.ParamName))
                    .Distinct()
                    .ToList();
                string summary = testNames.Any() ? string.Join(", ", testNames) : "General Lab Order";

                viewModels.Add(new PatientOrderViewModel
                {
                    Order = o,
                    IsPending = isPending,
                    ReportDateDisplay = displayReportDate,
                    HasResults = hasValues,
                    TestsSummary = summary
                });
            }

            GridPatientOrders.ItemsSource = viewModels;

            if (viewModels.Any())
            {
                GridPatientOrders.SelectedIndex = 0;
            }
            else
            {
                TxtSelectedOrderTitle.Text = "🔬 No orders found for this patient";
                GridSelectedOrderDetails.ItemsSource = null;
            }
        }

        private void GridPatientOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (GridPatientOrders.SelectedItem is PatientOrderViewModel vm)
            {
                TxtSelectedOrderTitle.Text = $"🔬 Test Details & Results for Order: {vm.OrderNo} ({vm.TestsSummary})";
                LoadOrderDetails(vm.Order);
            }
        }

        private void LoadOrderDetails(TestOrder order)
        {
            using var db = new PathoLabDbContext();
            var fullOrder = db.TestOrders.Include(o => o.Results).FirstOrDefault(o => o.Id == order.Id) ?? order;
            var templateIds = fullOrder.Results.Select(r => r.TemplateId).Distinct().ToList();
            var templatesMap = db.TestTemplates.Where(t => templateIds.Contains(t.Id)).ToDictionary(t => t.Id, t => t.TestName);

            var previewList = new List<OrderParamPreviewModel>();
            foreach (var r in fullOrder.Results)
            {
                string testName = templatesMap.TryGetValue(r.TemplateId, out var tn) ? PdfReportService.CleanTestName(tn) : "Investigation";
                string paramName = PdfReportService.CleanTestName(r.ParamName);

                previewList.Add(new OrderParamPreviewModel
                {
                    TestName = testName,
                    ParamName = paramName,
                    ResultValue = r.ResultValue ?? "",
                    Unit = r.Unit ?? "-",
                    NormalRange = r.NormalRange ?? "-",
                    Flag = string.IsNullOrWhiteSpace(r.Flag) ? "-" : r.Flag
                });
            }

            GridSelectedOrderDetails.ItemsSource = previewList;
        }

        private void BtnPrintReceipt_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                TestOrder? order = (btn.Tag as PatientOrderViewModel)?.Order ?? btn.Tag as TestOrder;
                if (order == null) return;

                using var db = new PathoLabDbContext();
                var lab = db.LabSettings.First();

                var fullOrder = db.TestOrders.Include(o => o.Results).FirstOrDefault(o => o.Id == order.Id) ?? order;
                var templateIds = fullOrder.Results.Select(r => r.TemplateId).Distinct().ToList();
                var dbTemplates = db.TestTemplates.Include(t => t.Parameters).Where(t => templateIds.Contains(t.Id)).ToList();
                var templates = templateIds.Select(id => dbTemplates.FirstOrDefault(dt => dt.Id == id)).Where(dt => dt != null).Cast<TestTemplate>().ToList();
                if (!templates.Any())
                {
                    templates = db.TestTemplates.Include(t => t.Parameters).Take(1).ToList();
                }

                string reportsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "reports");
                Directory.CreateDirectory(reportsDir);

                string safePatientNo = string.IsNullOrWhiteSpace(_patient.PatientNo) ? "Patient" : _patient.PatientNo;
                string fileName = $"Receipt_{order.OrderNo}_{safePatientNo}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                string pdfPath = Path.Combine(reportsDir, fileName);

                var prefs = PrintPreferencesService.Load();
                bool initUseCustom825 = prefs.PaperSize.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) ||
                                        prefs.PaperSize.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase);
                bool initFullPage = prefs.FullPageStretch;

                _pdfService.GenerateMultiTestReceiptPdf(order, _patient, templates, lab, pdfPath, letterheadOnly: false, fullPageZeroMargin: initFullPage, useClient85x115: initUseCustom825, paperSize: prefs.PaperSize);

                var promptDialog = new ReportActionDialog
                {
                    Owner = this
                };
                promptDialog.SetRegenerateCallback(
                    (paper, fullPage) =>
                    {
                        bool useCustom = paper.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) || paper.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase);
                        _pdfService.GenerateMultiTestReceiptPdf(order, _patient, templates, lab, pdfPath, letterheadOnly: false, fullPageZeroMargin: fullPage, useClient85x115: useCustom, paperSize: paper);
                        return pdfPath;
                    },
                    (paper, fullPage, dpi) =>
                    {
                        bool useCustom = paper.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) || paper.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase);
                        var doc = _pdfService.BuildReceiptDocument(order, _patient, templates, lab, letterheadOnly: false, fullPageZeroMargin: fullPage, useClient85x115: useCustom, paperSize: paper);
                        return _pdfService.RenderDocumentImages(doc, dpi);
                    },
                    prefs.PaperSize,
                    initFullPage);
                promptDialog.SetReceipt(pdfPath, _patient.Name, _patient.PatientNo, order.OrderNo, hasLetterhead: true);
                promptDialog.ShowDialog();
            }
        }

        private void GenerateAndPromptReport(TestOrder order, bool isLetterhead)
        {
            try
            {
                using var db = new PathoLabDbContext();
                var lab = db.LabSettings.First();

                var fullOrder = db.TestOrders.Include(o => o.Results).FirstOrDefault(o => o.Id == order.Id) ?? order;
                var templateIds = fullOrder.Results.Select(r => r.TemplateId).Distinct().ToList();
                var dbTemplates = db.TestTemplates.Include(t => t.Parameters).Where(t => templateIds.Contains(t.Id)).ToList();
                var templates = templateIds.Select(id => dbTemplates.FirstOrDefault(dt => dt.Id == id)).Where(dt => dt != null).Cast<TestTemplate>().ToList();
                if (!templates.Any())
                {
                    templates = db.TestTemplates.Include(t => t.Parameters).Take(1).ToList();
                }

                string reportsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "reports");
                Directory.CreateDirectory(reportsDir);

                string safePatientNo = string.IsNullOrWhiteSpace(_patient.PatientNo) ? "Patient" : _patient.PatientNo;
                string prefix = isLetterhead ? "Report_Letterhead" : "Report";
                string fileName = $"{prefix}_{safePatientNo}_{fullOrder.OrderNo}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                string pdfPath = Path.Combine(reportsDir, fileName);

                var prefs = PrintPreferencesService.Load();
                bool initUseCustom825 = prefs.PaperSize.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) ||
                                        prefs.PaperSize.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase);
                bool initFullPage = prefs.FullPageStretch;

                _pdfService.GenerateMultiTestReportPdf(fullOrder, _patient, templates, fullOrder.Results, lab, pdfPath, letterheadOnly: isLetterhead, fullPageZeroMargin: initFullPage, useClient85x115: initUseCustom825, paperSize: prefs.PaperSize);

                var promptDialog = new ReportActionDialog
                {
                    Owner = this
                };
                bool hasLetterhead = !isLetterhead;
                promptDialog.SetRegenerateCallback(
                    (paper, fullPage) =>
                    {
                        bool useCustom = paper.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) || paper.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase);
                        _pdfService.GenerateMultiTestReportPdf(fullOrder, _patient, templates, fullOrder.Results, lab, pdfPath, letterheadOnly: isLetterhead, fullPageZeroMargin: fullPage, useClient85x115: useCustom, paperSize: paper);
                        return pdfPath;
                    },
                    (paper, fullPage, dpi) =>
                    {
                        bool useCustom = paper.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) || paper.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase);
                        var doc = _pdfService.BuildReportDocument(fullOrder, _patient, templates, fullOrder.Results, lab, letterheadOnly: isLetterhead, fullPageZeroMargin: fullPage, useClient85x115: useCustom, paperSize: paper);
                        return _pdfService.RenderDocumentImages(doc, dpi);
                    },
                    prefs.PaperSize,
                    initFullPage);
                promptDialog.SetReport(pdfPath, _patient.Name, _patient.PatientNo, fullOrder.OrderNo, hasLetterhead: hasLetterhead);
                promptDialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating report: {ex.Message}", "Report Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnPrintReportLetterhead_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                TestOrder? order = (btn.Tag as PatientOrderViewModel)?.Order ?? btn.Tag as TestOrder;
                if (order == null) return;
                GenerateAndPromptReport(order, isLetterhead: true);
            }
        }

        private void BtnPrintReport_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                TestOrder? order = (btn.Tag as PatientOrderViewModel)?.Order ?? btn.Tag as TestOrder;
                if (order == null) return;
                GenerateAndPromptReport(order, isLetterhead: false);
            }
        }

        private void BtnEditResults_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                TestOrder? order = (btn.Tag as PatientOrderViewModel)?.Order ?? btn.Tag as TestOrder;
                if (order == null) return;

                using var db = new PathoLabDbContext();
                var fullOrder = db.TestOrders.Include(o => o.Results).FirstOrDefault(o => o.Id == order.Id) ?? order;
                OrderSelectedForEdit?.Invoke(fullOrder, _patient);
                Close();
            }
        }

        private void BtnBookNewOrder_Click(object sender, RoutedEventArgs e)
        {
            NewOrderRequested?.Invoke(_patient);
            Close();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
