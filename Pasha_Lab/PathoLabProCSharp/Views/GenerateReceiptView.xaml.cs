using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Models;
using PathoLabProCSharp.Services;

namespace PathoLabProCSharp.Views
{
    public class ReceiptItemModel
    {
        public int SrNo { get; set; }
        public string TestName { get; set; } = "";
        public string Department { get; set; } = "";
        public double Price { get; set; }
    }

    public partial class GenerateReceiptView : UserControl
    {
        private Patient? _patient;
        private List<TestTemplate> _templates = new();
        private TestEntryView? _sourceTestEntryView;
        private readonly PdfReportService _pdfService = new();
        private bool _isPaidUserEdited = false;

        public ObservableCollection<ReceiptItemModel> ReceiptItems { get; set; } = new();

        public GenerateReceiptView()
        {
            InitializeComponent();
            GridReceiptTests.ItemsSource = ReceiptItems;
            Loaded += (s, e) => ApplyUserPermissions();
            ApplyUserPermissions();
        }

        public void ApplyUserPermissions()
        {
            bool isAdmin = AuthService.IsAdmin;
            if (GridDiscount != null)
            {
                GridDiscount.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            }
            if (!isAdmin && TxtDiscount != null)
            {
                TxtDiscount.Text = "0";
            }
        }

        public void LoadOrderFromTestEntry(TestEntryView testEntryView)
        {
            _sourceTestEntryView = testEntryView;
            _patient = testEntryView.CurrentPatient;
            _templates = testEntryView.OrderedTests.Select(o => o.Template).ToList();

            if (_patient == null || !_templates.Any())
            {
                BorderEmptyState.Visibility = Visibility.Visible;
                GridActiveReceipt.Visibility = Visibility.Collapsed;
                return;
            }

            BorderEmptyState.Visibility = Visibility.Collapsed;
            GridActiveReceipt.Visibility = Visibility.Visible;

            // 1. Populate Patient & Order Meta Header
            string relPart = string.IsNullOrWhiteSpace(_patient.RelationName) ? "" : $" (S/O, D/O, W/O: {_patient.RelationName})";
            TxtReceiptPatientHeader.Text = $"👤 Patient: {_patient.Name}{relPart} | ID: {_patient.PatientNo} | CNIC: {_patient.Cnic} | Phone: {_patient.Phone} | Age/Gender: {_patient.Age} / {_patient.Gender}";

            string orderNo = testEntryView.EditingOrderNo ?? "New Booking";
            TxtReceiptOrderMeta.Text = $"Order: #{orderNo} | Sampling: {testEntryView.SamplingDateText} | Referred By: {testEntryView.ReferredByText}";

            // 2. Populate Itemized Tests Grid
            ReceiptItems.Clear();
            int sr = 1;
            foreach (var t in _templates)
            {
                ReceiptItems.Add(new ReceiptItemModel
                {
                    SrNo = sr++,
                    TestName = PdfReportService.CleanTestName(t.TestName),
                    Department = string.IsNullOrWhiteSpace(t.Department) ? "Clinical Laboratory" : t.Department,
                    Price = t.Price
                });
            }
            TxtTestsSummary.Text = $"Total Tests Booked: {ReceiptItems.Count} | Total Order Value: PKR {ReceiptItems.Sum(r => r.Price):N0}";

            // 3. Initialize Pricing Fields
            ApplyUserPermissions();

            double subtotal = _templates.Sum(t => t.Price);
            TxtSubtotal.Text = subtotal.ToString("N2");

            if (!_isPaidUserEdited)
            {
                if (testEntryView.CurrentPaidAmount > 0)
                {
                    TxtPaid.Text = testEntryView.CurrentPaidAmount.ToString("F2");
                    _isPaidUserEdited = true;
                }
                else
                {
                    double net = Math.Max(0, subtotal - (AuthService.IsAdmin ? testEntryView.CurrentDiscount : 0));
                    TxtPaid.Text = net.ToString("F2");
                }
            }

            if (AuthService.IsAdmin)
            {
                TxtDiscount.Text = testEntryView.CurrentDiscount.ToString("0");
            }
            else
            {
                TxtDiscount.Text = "0";
            }

            RecalculateBilling();
        }

        private void RecalculateBilling()
        {
            if (TxtSubtotal == null || TxtNetTotal == null || TxtPaid == null || TxtBalance == null) return;

            double.TryParse(TxtSubtotal.Text, out double subtotal);
            double discount = 0;
            if (AuthService.IsAdmin && TxtDiscount != null)
            {
                double.TryParse(TxtDiscount.Text, out discount);
            }

            double netTotal = Math.Max(0, subtotal - discount);
            TxtNetTotal.Text = $"PKR {netTotal:N2}";

            double.TryParse(TxtPaid.Text, out double paid);
            double balance = Math.Max(0, netTotal - paid);
            TxtBalance.Text = $"PKR {balance:N2}";

            // Update Badge
            if (balance <= 0)
            {
                BadgePaymentStatus.Background = new SolidColorBrush(Color.FromRgb(0xDC, 0xFC, 0xE7));
                TxtBadgePaymentStatus.Text = "PAID IN FULL";
                TxtBadgePaymentStatus.Foreground = new SolidColorBrush(Color.FromRgb(0x16, 0x65, 0x34));
                TxtBalance.Foreground = new SolidColorBrush(Color.FromRgb(0x16, 0x65, 0x34));
            }
            else
            {
                BadgePaymentStatus.Background = new SolidColorBrush(Color.FromRgb(0xFE, 0xE2, 0xE2));
                TxtBadgePaymentStatus.Text = $"DUE: PKR {balance:N0}";
                TxtBadgePaymentStatus.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x1B, 0x1B));
                TxtBalance.Foreground = (Brush)FindResource("DangerRed");
            }
        }

        private void Billing_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender == TxtPaid)
            {
                _isPaidUserEdited = true;
            }
            RecalculateBilling();
        }

        private void BtnMarkFullPayment_Click(object sender, RoutedEventArgs e)
        {
            double.TryParse(TxtSubtotal.Text, out double subtotal);
            double discount = 0;
            if (AuthService.IsAdmin && TxtDiscount != null)
            {
                double.TryParse(TxtDiscount.Text, out discount);
            }
            double netTotal = Math.Max(0, subtotal - discount);
            TxtPaid.Text = netTotal.ToString("F2");
            _isPaidUserEdited = true;
            RecalculateBilling();
        }

        private (TestOrder order, List<TestTemplate> templates, List<TestResult> results)? SaveOrderFromReceipt()
        {
            if (_patient == null || !_templates.Any() || _sourceTestEntryView == null)
            {
                MessageBox.Show("Please ensure a patient and tests are selected.", "Order Incomplete", MessageBoxButton.OK, MessageBoxImage.Warning);
                return null;
            }

            double.TryParse(TxtSubtotal.Text, out double subtotal);
            double discount = 0;
            if (AuthService.IsAdmin && TxtDiscount != null)
            {
                double.TryParse(TxtDiscount.Text, out discount);
            }
            double.TryParse(TxtPaid.Text, out double paid);

            // Delegate saving with updated billing values to TestEntryView
            var saved = _sourceTestEntryView.SaveOrderWithBilling(subtotal, discount, paid);

            // Update header with newly generated or confirmed order number
            string orderNo = saved.order.OrderNo;
            TxtReceiptOrderMeta.Text = $"Order: #{orderNo} | Sampling: {_sourceTestEntryView.SamplingDateText} | Referred By: {_sourceTestEntryView.ReferredByText}";

            return saved;
        }

        private void BtnSaveBooking_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = SaveOrderFromReceipt();
                if (result == null) return;

                MessageBox.Show(
                    $"Order #{result.Value.order.OrderNo} booked successfully!\n\n" +
                    $"• Patient: {_patient?.Name}\n" +
                    $"• Tests Booked: {result.Value.templates.Count}\n" +
                    $"• Subtotal: PKR {result.Value.order.Subtotal:N2}\n" +
                    $"• Discount: PKR {result.Value.order.Discount:N2}\n" +
                    $"• Net Total: PKR {result.Value.order.NetTotal:N2}\n" +
                    $"• Amount Paid: PKR {result.Value.order.PaidAmount:N2}\n" +
                    $"• Balance Due: PKR {result.Value.order.BalanceDue:N2}",
                    "Test Order Booked & Saved",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving test order: {ex.Message}", "Save Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnReceiptLetterhead_Click(object sender, RoutedEventArgs e)
        {
            GenerateReceiptPdfInternal(isLetterhead: true);
        }

        private void BtnReceiptComplete_Click(object sender, RoutedEventArgs e)
        {
            GenerateReceiptPdfInternal(isLetterhead: false);
        }

        private void GenerateReceiptPdfInternal(bool isLetterhead)
        {
            try
            {
                var result = SaveOrderFromReceipt();
                if (result == null) return;

                var order = result.Value.order;
                var templates = result.Value.templates;

                string reportsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "reports");
                Directory.CreateDirectory(reportsDir);

                string safePatientNo = string.IsNullOrWhiteSpace(_patient?.PatientNo) ? "Patient" : _patient.PatientNo;
                string suffix = isLetterhead ? "_Letterhead" : "";
                string fileName = $"Receipt_{order.OrderNo}_{safePatientNo}_{DateTime.Now:yyyyMMdd_HHmmss}{suffix}.pdf";
                string pdfPath = Path.Combine(reportsDir, fileName);

                using var db = new PathoLabDbContext();
                var lab = db.LabSettings.First();
                var prefs = PrintPreferencesService.Load();
                bool initUseCustom825 = prefs.PaperSize.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) ||
                                        prefs.PaperSize.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase);
                bool initFullPage = prefs.FullPageStretch;

                _pdfService.GenerateMultiTestReceiptPdf(order, _patient!, templates, lab, pdfPath, letterheadOnly: isLetterhead, fullPageZeroMargin: initFullPage, useClient85x115: initUseCustom825, paperSize: prefs.PaperSize);

                var promptDialog = new ReportActionDialog
                {
                    Owner = Window.GetWindow(this)
                };
                bool hasLetterhead = !isLetterhead;
                promptDialog.SetRegenerateCallback(
                    (paper, fullPage) =>
                    {
                        bool useCustom = paper.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) || paper.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase);
                        _pdfService.GenerateMultiTestReceiptPdf(order, _patient!, templates, lab, pdfPath, letterheadOnly: isLetterhead, fullPageZeroMargin: fullPage, useClient85x115: useCustom, paperSize: paper);
                        return pdfPath;
                    },
                    (paper, fullPage, dpi) =>
                    {
                        bool useCustom = paper.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) || paper.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase);
                        var doc = _pdfService.BuildReceiptDocument(order, _patient!, templates, lab, letterheadOnly: isLetterhead, fullPageZeroMargin: fullPage, useClient85x115: useCustom, paperSize: paper);
                        return _pdfService.RenderDocumentImages(doc, dpi);
                    },
                    prefs.PaperSize,
                    initFullPage);
                promptDialog.SetReceipt(pdfPath, _patient!.Name, _patient.PatientNo, order.OrderNo, hasLetterhead: hasLetterhead);
                promptDialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating receipt: {ex.Message}", "Receipt Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnGoToTestEntry_Click(object sender, RoutedEventArgs e)
        {
            (Window.GetWindow(this) as MainWindow)?.SwitchPage(1);
        }

        private void BtnGoToPatients_Click(object sender, RoutedEventArgs e)
        {
            (Window.GetWindow(this) as MainWindow)?.SwitchPage(0);
        }

        private void NumericDecimalOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"^[0-9.]+$");
        }
    }
}
