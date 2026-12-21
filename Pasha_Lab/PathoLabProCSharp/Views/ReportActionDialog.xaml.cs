using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using PathoLabProCSharp.Services;

namespace PathoLabProCSharp.Views
{
    public partial class ReportActionDialog : Window
    {
        private string _pdfPath = "";
        private string _orderNo = "";
        private bool _hasLetterhead = true;
        private bool _isInitializing = true;
        private string _generatedPaperSize = "A4";
        private bool _generatedFullPage = true;
        private Func<string, bool, string>? _regeneratePdf;
        private Func<string, bool, int, List<byte[]>>? _renderImages;

        public ReportActionDialog()
        {
            InitializeComponent();
            PopulatePrinters();
            _isInitializing = false;
        }

        private void PopulatePrinters()
        {
            try
            {
                var printers = DirectPrinterService.GetAvailablePrinters();
                CmbPrinters.Items.Clear();
                if (printers.Count == 0)
                {
                    CmbPrinters.Items.Add(new PrinterChoice { Name = "", DisplayName = "(Default Windows Printer)" });
                    CmbPrinters.SelectedIndex = 0;
                    return;
                }

                foreach (var p in printers)
                {
                    CmbPrinters.Items.Add(p);
                }
                CmbPrinters.SelectedIndex = 0;
            }
            catch { }
        }

        public void SetRegenerateCallback(
            Func<string, bool, string> regenerateCallback,
            Func<string, bool, int, List<byte[]>>? renderImagesCallback = null,
            string initialPaperSize = "A4",
            bool initialFullPage = true)
        {
            _regeneratePdf = regenerateCallback;
            _renderImages = renderImagesCallback;
            _generatedPaperSize = initialPaperSize;
            _generatedFullPage = initialFullPage;
        }

        public void SetReport(string pdfPath, string patientName, string patientNo, string orderNo, bool hasLetterhead)
        {
            _pdfPath = pdfPath;
            _orderNo = orderNo;
            _hasLetterhead = hasLetterhead;
            Title = "Clinical Report Generated - Print or View";
            TxtTitle.Text = "📄 Report Generated Successfully";
            TxtSubtitle.Text = $"Patient: {patientName} | ID: {patientNo} | Order: {orderNo}";
            TxtFilePath.Text = $"Saved to: {Path.GetFileName(pdfPath)}";

            if (hasLetterhead)
            {
                TxtBadge.Text = "🎨 Report (With Letterhead)";
                BadgeReportType.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xFE, 0xF3, 0xC7));
                TxtBadge.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x92, 0x40, 0x0E));
            }
            else
            {
                TxtBadge.Text = "⚫ Report (Without Letterhead)";
                BadgeReportType.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF1, 0xF5, 0xF9));
                TxtBadge.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x33, 0x41, 0x55));
            }

            ApplyDefaultPreferences();
        }

        public void SetReceipt(string pdfPath, string patientName, string patientNo, string orderNo, bool hasLetterhead = true)
        {
            _pdfPath = pdfPath;
            _orderNo = orderNo;
            _hasLetterhead = hasLetterhead;
            Title = "Official Cash Receipt Generated - Print or View";
            TxtTitle.Text = "🧾 Receipt Generated Successfully";
            TxtSubtitle.Text = $"Patient: {patientName} | ID: {patientNo} | Order: {orderNo}";
            TxtFilePath.Text = $"Saved to: {Path.GetFileName(pdfPath)}";

            if (hasLetterhead)
            {
                TxtBadge.Text = "🎨 Receipt (With Letterhead)";
                BadgeReportType.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xDC, 0xFC, 0xE7));
                TxtBadge.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x16, 0x65, 0x34));
            }
            else
            {
                TxtBadge.Text = "⚫ Receipt (Without Letterhead)";
                BadgeReportType.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF1, 0xF5, 0xF9));
                TxtBadge.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x33, 0x41, 0x55));
            }

            BtnViewEdge.Content = "👁️ View Receipt";

            ApplyDefaultPreferences();
        }

        /// <summary>
        /// Loads saved user printing preferences or falls back to HP LaserJet 1320 PCL 5 defaults:
        /// Paper size: A4 | Scale: Actual size | Quality: 600 dpi | Color: Black & White | Full-Page Coverage: True
        /// </summary>
        private void ApplyDefaultPreferences()
        {
            var prefs = PrintPreferencesService.Load();
            ApplyPreferencesObject(prefs);
        }

        private void ApplyPreferencesObject(PrintPreferences prefs)
        {
            _isInitializing = true;

            // 1. Paper size (Default: A4)
            string mappedPaper = prefs.PaperSize.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase) ? "8.25x11.5" : prefs.PaperSize;
            SelectComboByTag(CmbPaperSize, mappedPaper, defaultIndex: 0);

            // 2. Scale (Default: Actual size)
            if (prefs.ScaleMode.Equals("Actual", StringComparison.OrdinalIgnoreCase))
            {
                CmbScale.SelectedIndex = 0;
                CmbScale.Text = "Actual size";
            }
            else if (prefs.ScaleMode.Equals("FitToPage", StringComparison.OrdinalIgnoreCase))
            {
                CmbScale.SelectedIndex = 1;
                CmbScale.Text = "Fit to page";
            }
            else if (prefs.ScaleMode.Equals("FitToPaper", StringComparison.OrdinalIgnoreCase))
            {
                CmbScale.SelectedIndex = 2;
                CmbScale.Text = "Fit to paper";
            }
            else
            {
                SelectComboByTagOrText(CmbScale, prefs.ScaleMode, $"{prefs.ScaleMode} %");
            }

            // 3. Quality (Default: 600 dpi)
            SelectComboByTagOrText(CmbQuality, prefs.QualityDpi.ToString(), $"{prefs.QualityDpi} dpi");

            // 4. Full-Page / Margins: None (Default: Checked)
            if (ChkFullPageMargins != null)
            {
                ChkFullPageMargins.IsChecked = prefs.FullPageStretch;
            }

            // 5. Color Mode (Default: Black & White / Monochrome)
            bool wantColor = prefs.ColorMode.Equals("Color", StringComparison.OrdinalIgnoreCase);
            CmbColorMode.SelectedIndex = wantColor ? 0 : 1;

            // 6. Preferred Printer (prioritize saved printer or HP LaserJet 1320 PCL 5)
            string targetPrinter = DirectPrinterService.GetPreferredPrinterName(prefs.PreferredPrinter);
            if (!string.IsNullOrWhiteSpace(targetPrinter) && CmbPrinters.Items.Count > 0)
            {
                for (int i = 0; i < CmbPrinters.Items.Count; i++)
                {
                    if (CmbPrinters.Items[i] is PrinterChoice pc &&
                        pc.Name.Equals(targetPrinter, StringComparison.OrdinalIgnoreCase))
                    {
                        CmbPrinters.SelectedIndex = i;
                        break;
                    }
                }
            }

            _isInitializing = false;
            UpdatePreferencesSummary();
        }

        private static void SelectComboByTag(ComboBox cmb, string tagValue, int defaultIndex = 0)
        {
            for (int i = 0; i < cmb.Items.Count; i++)
            {
                if (cmb.Items[i] is ComboBoxItem item &&
                    string.Equals(item.Tag?.ToString(), tagValue, StringComparison.OrdinalIgnoreCase))
                {
                    cmb.SelectedIndex = i;
                    return;
                }
            }
            cmb.SelectedIndex = defaultIndex;
        }

        private static void SelectComboByTagOrText(ComboBox cmb, string tagValue, string displayText)
        {
            for (int i = 0; i < cmb.Items.Count; i++)
            {
                if (cmb.Items[i] is ComboBoxItem item &&
                    string.Equals(item.Tag?.ToString(), tagValue, StringComparison.OrdinalIgnoreCase))
                {
                    cmb.SelectedIndex = i;
                    cmb.Text = item.Content?.ToString() ?? displayText;
                    return;
                }
            }
            cmb.SelectedItem = null;
            cmb.Text = displayText;
        }

        private void PreferenceControl_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            UpdatePreferencesSummary();
            if (ReferenceEquals(sender, CmbPaperSize))
            {
                EnsurePdfMatchesSelectedLayout();
            }
        }

        private void PreferenceCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            UpdatePreferencesSummary();
            EnsurePdfMatchesSelectedLayout();
        }

        private void CmbScale_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            UpdatePreferencesSummary();
        }

        private void CmbQuality_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            UpdatePreferencesSummary();
        }

        private string GetSelectedPaperSize()
        {
            return (CmbPaperSize?.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "A4";
        }

        private string GetSelectedPrinterName()
        {
            return (CmbPrinters?.SelectedItem as PrinterChoice)?.Name ?? string.Empty;
        }

        private (string mode, string label) GetCurrentScale()
        {
            if (CmbScale?.SelectedItem is ComboBoxItem item && item.Tag != null)
            {
                string tag = item.Tag.ToString() ?? "Actual";
                if (tag.Equals("Actual", StringComparison.OrdinalIgnoreCase)) return ("Actual", "Actual size");
                if (tag.Equals("FitToPage", StringComparison.OrdinalIgnoreCase)) return ("FitToPage", "Fit to page");
                if (tag.Equals("FitToPaper", StringComparison.OrdinalIgnoreCase)) return ("FitToPaper", "Fit to paper");
            }

            string text = (CmbScale?.Text ?? "Actual size").Trim();
            if (text.Contains("Actual", StringComparison.OrdinalIgnoreCase)) return ("Actual", "Actual size");
            if (text.Contains("Fit to page", StringComparison.OrdinalIgnoreCase)) return ("FitToPage", "Fit to page");
            if (text.Contains("Fit to paper", StringComparison.OrdinalIgnoreCase)) return ("FitToPaper", "Fit to paper");

            string digitsOnly = Regex.Replace(text, @"[^\d]", "");
            if (int.TryParse(digitsOnly, out int s) && s >= 25 && s <= 400)
            {
                return (s.ToString(), $"{s}%");
            }
            return ("Actual", "Actual size");
        }

        private int GetCurrentQualityDpi()
        {
            if (CmbQuality?.SelectedItem is ComboBoxItem item && item.Tag != null &&
                int.TryParse(item.Tag.ToString(), out int tagDpi))
            {
                return tagDpi;
            }

            string text = CmbQuality?.Text ?? "600";
            string digitsOnly = Regex.Replace(text, @"[^\d]", "");
            if (int.TryParse(digitsOnly, out int d) && d >= 72 && d <= 4800)
            {
                return d;
            }
            return 600;
        }

        private void UpdatePreferencesSummary()
        {
            if (TxtPrefSummary == null || TxtPrintPill == null || TxtEdgePill == null) return;

            string paper = GetSelectedPaperSize();
            var (_, scaleLabel) = GetCurrentScale();
            int dpi = GetCurrentQualityDpi();
            bool isColor = CmbColorMode?.SelectedIndex == 0;
            string colorLabel = isColor ? "Color" : "Black & White";
            string colorIcon = isColor ? "🎨" : "⚫";
            bool fullPage = ChkFullPageMargins?.IsChecked != false;
            string coverageLabel = fullPage ? "No Borders" : "Margins";

            TxtPrefSummary.Text = $"{paper} | {scaleLabel} | {dpi} dpi | {colorLabel} | {coverageLabel}";
            string pillText = $"📄 {paper}  •  🔍 {scaleLabel}  •  {dpi} dpi  •  {colorIcon} {colorLabel}";
            TxtPrintPill.Text = pillText;
            TxtEdgePill.Text = pillText;

            if (CmbPrinters?.SelectedItem is PrinterChoice pc && !string.IsNullOrWhiteSpace(pc.Name))
            {
                TxtPrinterSubtitle.Text = $"Target: {pc.Name}";
            }
            else
            {
                TxtPrinterSubtitle.Text = "Auto-Detect Default Printer";
            }
        }

        private void BtnSavePrefs_Click(object sender, RoutedEventArgs e)
        {
            var (scaleMode, scaleLabel) = GetCurrentScale();
            int dpi = GetCurrentQualityDpi();
            bool fullPage = ChkFullPageMargins?.IsChecked != false;
            string paper = GetSelectedPaperSize();
            bool isColor = CmbColorMode?.SelectedIndex == 0;
            string colorMode = isColor ? "Color" : "Monochrome";
            string printerName = GetSelectedPrinterName();

            var prefs = new PrintPreferences
            {
                PaperSize = paper,
                ScaleMode = scaleMode,
                QualityDpi = dpi,
                ColorMode = colorMode,
                PreferredPrinter = printerName,
                MarginsNone = fullPage,
                FullPageStretch = fullPage
            };

            PrintPreferencesService.Save(prefs);
            EdgePrintSettingsHelper.ApplyEdgePrintPreferences(paper, scaleMode, dpi, isColor, fullPage);
            EnsurePdfMatchesSelectedLayout();

            MessageBox.Show(
                $"Default printing preferences saved!\n\n" +
                $"• Paper Size: {paper}\n" +
                $"• Scale: {scaleLabel}\n" +
                $"• Quality: {dpi} dpi\n" +
                $"• Color Mode: {(isColor ? "Color" : "Black & White")}\n" +
                $"• Full-Page Coverage (No Borders): {(fullPage ? "Yes" : "No")}" +
                (string.IsNullOrWhiteSpace(printerName) ? "" : $"\n• Printer: {printerName}"),
                "Preferences Saved",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void BtnResetPrefs_Click(object sender, RoutedEventArgs e)
        {
            var defaults = PrintPreferencesService.ResetToDefaults();
            ApplyPreferencesObject(defaults);
            EdgePrintSettingsHelper.ApplyEdgePrintPreferences(defaults.PaperSize, defaults.ScaleMode, defaults.QualityDpi, isColor: false, marginsNone: defaults.MarginsNone);
            EnsurePdfMatchesSelectedLayout();
        }

        private void EnsurePdfMatchesSelectedLayout()
        {
            if (_regeneratePdf == null) return;

            string selectedPaper = GetSelectedPaperSize();
            bool wantFullPage = ChkFullPageMargins?.IsChecked != false;

            if (!string.Equals(selectedPaper, _generatedPaperSize, StringComparison.OrdinalIgnoreCase) ||
                wantFullPage != _generatedFullPage)
            {
                try
                {
                    string updatedPath = _regeneratePdf(selectedPaper, wantFullPage);
                    if (!string.IsNullOrWhiteSpace(updatedPath) && File.Exists(updatedPath))
                    {
                        _pdfPath = updatedPath;
                        _generatedPaperSize = selectedPaper;
                        _generatedFullPage = wantFullPage;
                        TxtFilePath.Text = $"Saved to: {Path.GetFileName(_pdfPath)}";
                    }
                }
                catch { }
            }
        }

        public static bool PrintPdfSilently(string pdfPath)
        {
            return DirectPrinterService.PrintPdfFallback(pdfPath);
        }

        private void BtnDirectPrint_Click(object sender, RoutedEventArgs e)
        {
            EnsurePdfMatchesSelectedLayout();

            if (string.IsNullOrEmpty(_pdfPath) || !File.Exists(_pdfPath))
            {
                MessageBox.Show("Report PDF file not found.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string paper = GetSelectedPaperSize();
            var (scaleMode, scaleLabel) = GetCurrentScale();
            int dpi = GetCurrentQualityDpi();
            bool isColor = CmbColorMode?.SelectedIndex == 0;
            bool marginsNone = ChkFullPageMargins?.IsChecked != false;
            string selectedPrinter = GetSelectedPrinterName();

            // Sync Edge preferences as well
            EdgePrintSettingsHelper.ApplyEdgePrintPreferences(paper, scaleMode, dpi, isColor, marginsNone);

            BtnDirectPrint.IsEnabled = false;
            try
            {
                bool sent = false;
                string printerUsed = selectedPrinter;

                if (_renderImages != null)
                {
                    var pagePngs = _renderImages(paper, marginsNone, dpi);
                    sent = DirectPrinterService.PrintImages(
                        pagePngs,
                        selectedPrinter,
                        paper,
                        scaleMode,
                        dpi,
                        isColor,
                        marginsNone,
                        $"Pasha Lab - {_orderNo}",
                        out printerUsed);
                }

                if (!sent && _renderImages == null)
                {
                    sent = DirectPrinterService.PrintPdfFallback(_pdfPath);
                }

                if (sent)
                {
                    string colorLabel = isColor ? "Color" : "Black & White";
                    MessageBox.Show(
                        $"Document sent to printer successfully.\n\n" +
                        $"• Printer: {(string.IsNullOrWhiteSpace(printerUsed) ? "Default Printer" : printerUsed)}\n" +
                        $"• Paper Size: {paper}\n" +
                        $"• Scale: {scaleLabel}\n" +
                        $"• Quality: {dpi} dpi\n" +
                        $"• Color Mode: {colorLabel}\n" +
                        $"• Margins: {(marginsNone ? "None (Full-Page Coverage)" : "Standard")}",
                        "Print Sent",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    Close();
                }
                else
                {
                    MessageBox.Show(
                        $"Direct print could not complete ({printerUsed}).\nOpening document in Microsoft Edge so you can print manually with Ctrl+P.",
                        "Printer Notice",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    OpenInEdge();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Printing error:\n{ex.Message}\n\nOpening document in Microsoft Edge as fallback.",
                    "Printer Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                OpenInEdge();
            }
            finally
            {
                BtnDirectPrint.IsEnabled = true;
            }
        }

        private void BtnViewEdge_Click(object sender, RoutedEventArgs e)
        {
            EnsurePdfMatchesSelectedLayout();

            if (string.IsNullOrEmpty(_pdfPath) || !File.Exists(_pdfPath))
            {
                MessageBox.Show("Report PDF file not found.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string paper = GetSelectedPaperSize();
            var (scaleMode, _) = GetCurrentScale();
            int dpi = GetCurrentQualityDpi();
            bool isColor = CmbColorMode?.SelectedIndex == 0;
            bool marginsNone = ChkFullPageMargins?.IsChecked != false;

            EdgePrintSettingsHelper.ApplyEdgePrintPreferences(paper, scaleMode, dpi, isColor, marginsNone);
            OpenInEdge();
            Close();
        }

        private void OpenInEdge()
        {
            try
            {
                string? edgePath = EdgePrintSettingsHelper.GetEdgeExecutablePath();
                if (!string.IsNullOrEmpty(edgePath) && File.Exists(edgePath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = edgePath,
                        Arguments = $"\"{_pdfPath}\"",
                        UseShellExecute = false
                    });
                }
                else
                {
                    Process.Start(new ProcessStartInfo(_pdfPath) { UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open viewer: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            if (File.Exists(_pdfPath))
            {
                try
                {
                    Process.Start("explorer.exe", $"/select,\"{_pdfPath}\"");
                }
                catch { }
            }
            else if (!string.IsNullOrEmpty(_pdfPath))
            {
                string? dir = Path.GetDirectoryName(_pdfPath);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                {
                    try { Process.Start("explorer.exe", dir); } catch { }
                }
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
