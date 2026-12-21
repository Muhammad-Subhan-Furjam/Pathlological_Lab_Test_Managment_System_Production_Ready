using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Printing;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PathoLabProCSharp.Services
{
    public sealed class PrinterChoice
    {
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
        public bool IsHpLaserJet1320 { get; set; }
        public override string ToString() => DisplayName;
    }

    /// <summary>
    /// Native WPF XPS/GDI Direct Printing Service tailored for monochrome laser printers
    /// such as HP LaserJet 1320 PCL 5 (A4, Actual Size 1:1, 600 DPI, Monochrome, Borderless/Full-Page).
    /// </summary>
    public static class DirectPrinterService
    {
        public static List<PrinterChoice> GetAvailablePrinters()
        {
            var result = new List<PrinterChoice>();
            try
            {
                using var server = new LocalPrintServer();
                string? defaultName = null;
                try
                {
                    defaultName = LocalPrintServer.GetDefaultPrintQueue()?.Name;
                }
                catch { }

                var queues = server.GetPrintQueues(new[]
                {
                    EnumeratedPrintQueueTypes.Local,
                    EnumeratedPrintQueueTypes.Connections
                });

                foreach (var q in queues)
                {
                    try
                    {
                        bool isDefault = !string.IsNullOrWhiteSpace(defaultName) &&
                                         string.Equals(q.Name, defaultName, StringComparison.OrdinalIgnoreCase);
                        bool isHp1320 = q.Name.Contains("LaserJet 1320", StringComparison.OrdinalIgnoreCase) ||
                                        q.Name.Contains("1320 PCL", StringComparison.OrdinalIgnoreCase);

                        string suffix = isHp1320 && isDefault ? " (HP 1320 • Default)"
                                      : isHp1320 ? " (Recommended)"
                                      : isDefault ? " (Default)"
                                      : "";

                        result.Add(new PrinterChoice
                        {
                            Name = q.Name,
                            DisplayName = q.Name + suffix,
                            IsDefault = isDefault,
                            IsHpLaserJet1320 = isHp1320
                        });
                    }
                    catch { }
                }
            }
            catch { }

            return result
                .OrderByDescending(p => p.IsHpLaserJet1320)
                .ThenByDescending(p => p.IsDefault)
                .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static string GetPreferredPrinterName(string? savedPrinterName)
        {
            var printers = GetAvailablePrinters();
            if (!string.IsNullOrWhiteSpace(savedPrinterName))
            {
                var exact = printers.FirstOrDefault(p => p.Name.Equals(savedPrinterName, StringComparison.OrdinalIgnoreCase));
                if (exact != null) return exact.Name;
            }

            var hp1320 = printers.FirstOrDefault(p => p.IsHpLaserJet1320);
            if (hp1320 != null) return hp1320.Name;

            var def = printers.FirstOrDefault(p => p.IsDefault);
            if (def != null) return def.Name;

            return printers.FirstOrDefault()?.Name ?? string.Empty;
        }

        public static (double widthDip, double heightDip) GetPaperSizeDips(string paperSize)
        {
            string norm = (paperSize ?? "A4").Trim();
            if (norm.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) ||
                norm.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase))
            {
                return (8.25 * 96.0, 11.5 * 96.0); // 792 x 1104 DIPs
            }
            if (norm.Equals("Letter", StringComparison.OrdinalIgnoreCase))
            {
                return (8.5 * 96.0, 11.0 * 96.0); // 816 x 1056 DIPs
            }
            if (norm.Equals("Legal", StringComparison.OrdinalIgnoreCase))
            {
                return (8.5 * 96.0, 14.0 * 96.0); // 816 x 1344 DIPs
            }
            // Standard ISO A4 (210 x 297 mm)
            return (210.0 / 25.4 * 96.0, 297.0 / 25.4 * 96.0);
        }

        public static bool PrintImages(
            IReadOnlyList<byte[]> pagePngs,
            string? printerName,
            string paperSize,
            string scaleMode,
            int dpi,
            bool isColor,
            bool fullPageZeroMargin,
            string jobTitle,
            out string statusDetail)
        {
            statusDetail = string.Empty;
            if (pagePngs == null || pagePngs.Count == 0)
            {
                statusDetail = "No rendered pages available to print.";
                return false;
            }

            using var server = new LocalPrintServer();
            PrintQueue? queue = null;

            string resolvedPrinter = GetPreferredPrinterName(printerName);
            if (!string.IsNullOrWhiteSpace(resolvedPrinter))
            {
                try
                {
                    queue = server.GetPrintQueues(new[]
                    {
                        EnumeratedPrintQueueTypes.Local,
                        EnumeratedPrintQueueTypes.Connections
                    }).FirstOrDefault(q => q.Name.Equals(resolvedPrinter, StringComparison.OrdinalIgnoreCase));
                }
                catch { }
            }

            queue ??= LocalPrintServer.GetDefaultPrintQueue();
            if (queue == null)
            {
                statusDetail = "No Windows printer found. Please connect HP LaserJet 1320 PCL 5 or set a default printer.";
                return false;
            }

            queue.Refresh();
            var (paperW, paperH) = GetPaperSizeDips(paperSize);

            // Configure PrintTicket tailored for HP LaserJet 1320 PCL 5 and general Windows print drivers
            PrintCapabilities? caps = null;
            try { caps = queue.GetPrintCapabilities(); } catch { }

            var desiredTicket = queue.UserPrintTicket != null ? queue.UserPrintTicket.Clone() : new PrintTicket();

            // 1. Paper size
            PageMediaSizeName mediaName = PageMediaSizeName.ISOA4;
            if (paperSize.Equals("Letter", StringComparison.OrdinalIgnoreCase))
                mediaName = PageMediaSizeName.NorthAmericaLetter;
            else if (paperSize.Equals("Legal", StringComparison.OrdinalIgnoreCase))
                mediaName = PageMediaSizeName.NorthAmericaLegal;
            else if (paperSize.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) ||
                     paperSize.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase))
                mediaName = PageMediaSizeName.Unknown;

            desiredTicket.PageMediaSize = mediaName == PageMediaSizeName.Unknown
                ? new PageMediaSize(PageMediaSizeName.Unknown, paperW, paperH)
                : new PageMediaSize(mediaName);

            // 2. Color mode (Monochrome for Black & White PCL 5 default)
            desiredTicket.OutputColor = isColor ? OutputColor.Color : OutputColor.Monochrome;

            // 3. Resolution / DPI (pick closest supported hardware resolution, preferring 600 dpi on HP LaserJet 1320)
            if (caps?.PageResolutionCapability != null && caps.PageResolutionCapability.Count > 0)
            {
                var bestRes = caps.PageResolutionCapability
                    .OrderBy(r => Math.Abs((r.X ?? dpi) - dpi) + Math.Abs((r.Y ?? dpi) - dpi))
                    .FirstOrDefault();
                if (bestRes != null)
                    desiredTicket.PageResolution = bestRes;
            }
            else
            {
                desiredTicket.PageResolution = new PageResolution(dpi, dpi);
            }

            // 4. Full-page coverage / borderless when supported
            if (fullPageZeroMargin && caps?.PageBorderlessCapability != null &&
                caps.PageBorderlessCapability.Contains(PageBorderless.Borderless))
            {
                desiredTicket.PageBorderless = PageBorderless.Borderless;
            }
            else if (!fullPageZeroMargin && caps?.PageBorderlessCapability != null &&
                     caps.PageBorderlessCapability.Contains(PageBorderless.None))
            {
                desiredTicket.PageBorderless = PageBorderless.None;
            }

            desiredTicket.PageScalingFactor = 100;

            PrintTicket finalTicket = desiredTicket;
            try
            {
                var validated = queue.MergeAndValidatePrintTicket(queue.UserPrintTicket, desiredTicket);
                if (validated.ValidatedPrintTicket != null)
                    finalTicket = validated.ValidatedPrintTicket;
            }
            catch { }

            PrintCapabilities? finalCaps = caps;
            try { finalCaps = queue.GetPrintCapabilities(finalTicket); } catch { }

            // Build XPS FixedDocument with exact DIP sizing and optional Gray8 monochrome pass
            var fixedDoc = new FixedDocument();
            fixedDoc.DocumentPaginator.PageSize = new Size(paperW, paperH);

            string normScale = (scaleMode ?? "Actual").Trim();

            foreach (byte[] pngBytes in pagePngs)
            {
                BitmapSource bitmap = DecodeBitmap(pngBytes, convertToMonochrome: !isColor);

                // Source document was rendered at target paper dimensions (paperW x paperH DIPs)
                double docW = paperW;
                double docH = paperH;

                double drawW = docW;
                double drawH = docH;
                double left = 0;
                double top = 0;

                if (normScale.Equals("FitToPage", StringComparison.OrdinalIgnoreCase) ||
                    normScale.Contains("Fit to page", StringComparison.OrdinalIgnoreCase))
                {
                    var imgArea = finalCaps?.PageImageableArea;
                    double availX = imgArea?.OriginWidth ?? 12.0;
                    double availY = imgArea?.OriginHeight ?? 12.0;
                    double availW = imgArea?.ExtentWidth ?? (paperW - 24.0);
                    double availH = imgArea?.ExtentHeight ?? (paperH - 24.0);

                    if (!fullPageZeroMargin)
                    {
                        availX = Math.Max(availX, 16.0);
                        availY = Math.Max(availY, 16.0);
                        availW = Math.Min(availW, paperW - (availX * 2.0));
                        availH = Math.Min(availH, paperH - (availY * 2.0));
                    }

                    double factor = Math.Min(availW / docW, availH / docH);
                    drawW = docW * factor;
                    drawH = docH * factor;
                    left = availX + ((availW - drawW) / 2.0);
                    top = availY + ((availH - drawH) / 2.0);
                }
                else if (normScale.Equals("FitToPaper", StringComparison.OrdinalIgnoreCase) ||
                         normScale.Contains("Fit to paper", StringComparison.OrdinalIgnoreCase))
                {
                    double factor = Math.Min(paperW / docW, paperH / docH);
                    drawW = docW * factor;
                    drawH = docH * factor;
                    left = (paperW - drawW) / 2.0;
                    top = (paperH - drawH) / 2.0;
                }
                else if (normScale.Equals("Actual", StringComparison.OrdinalIgnoreCase) ||
                         normScale.Contains("Actual", StringComparison.OrdinalIgnoreCase))
                {
                    drawW = docW;
                    drawH = docH;
                    left = (paperW - drawW) / 2.0;
                    top = (paperH - drawH) / 2.0;
                }
                else
                {
                    string digits = Regex.Replace(normScale, @"[^\d]", "");
                    double pct = (int.TryParse(digits, out int customPct) && customPct >= 25 && customPct <= 400)
                        ? customPct / 100.0
                        : 1.0;
                    drawW = docW * pct;
                    drawH = docH * pct;
                    left = (paperW - drawW) / 2.0;
                    top = (paperH - drawH) / 2.0;
                }

                var fixedPage = new FixedPage
                {
                    Width = paperW,
                    Height = paperH,
                    Background = Brushes.White
                };

                var imgControl = new Image
                {
                    Source = bitmap,
                    Width = drawW,
                    Height = drawH,
                    Stretch = Stretch.Fill
                };
                RenderOptions.SetBitmapScalingMode(imgControl, BitmapScalingMode.HighQuality);

                FixedPage.SetLeft(imgControl, left);
                FixedPage.SetTop(imgControl, top);
                fixedPage.Children.Add(imgControl);

                fixedPage.Measure(new Size(paperW, paperH));
                fixedPage.Arrange(new Rect(0, 0, paperW, paperH));
                fixedPage.UpdateLayout();

                var pageContent = new PageContent();
                ((IAddChild)pageContent).AddChild(fixedPage);
                fixedDoc.Pages.Add(pageContent);
            }

            queue.CurrentJobSettings.Description = string.IsNullOrWhiteSpace(jobTitle) ? "Pasha Lab Report" : jobTitle;
            var writer = PrintQueue.CreateXpsDocumentWriter(queue);
            writer.Write(fixedDoc, finalTicket);

            statusDetail = queue.Name;
            return true;
        }

        private static BitmapSource DecodeBitmap(byte[] pngBytes, bool convertToMonochrome)
        {
            using var ms = new MemoryStream(pngBytes);
            var decoder = new BitmapImage();
            decoder.BeginInit();
            decoder.CacheOption = BitmapCacheOption.OnLoad;
            decoder.StreamSource = ms;
            decoder.EndInit();
            decoder.Freeze();

            if (!convertToMonochrome)
                return decoder;

            // Convert cleanly to 8-bit grayscale so monochrome PCL 5 drivers print crisp toner without RGB color halftone dither
            var gray = new FormatConvertedBitmap(decoder, PixelFormats.Gray8, null, 0.0);
            gray.Freeze();
            return gray;
        }

        public static bool PrintPdfFallback(string pdfPath)
        {
            if (!File.Exists(pdfPath)) return false;

            try
            {
                string? edgePath = EdgePrintSettingsHelper.GetEdgeExecutablePath();
                if (!string.IsNullOrEmpty(edgePath) && File.Exists(edgePath))
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = edgePath,
                        Arguments = $"--headless --print-to-default-printer \"{pdfPath}\"",
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden,
                        UseShellExecute = false
                    };
                    using var proc = Process.Start(psi);
                    return true;
                }

                var printPsi = new ProcessStartInfo(pdfPath)
                {
                    Verb = "print",
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    UseShellExecute = true
                };
                using var shellProc = Process.Start(printPsi);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
