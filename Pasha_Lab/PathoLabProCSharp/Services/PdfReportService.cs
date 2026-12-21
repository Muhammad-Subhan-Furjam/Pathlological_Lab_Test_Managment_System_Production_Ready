using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using PathoLabProCSharp.Models;
using PathoLabProCSharp.Data;
using Microsoft.EntityFrameworkCore;

namespace PathoLabProCSharp.Services
{
    public class PdfReportService
    {
        static PdfReportService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        private static byte[]? _cachedLogoBytes;
        private static byte[]? GetLogoBytes()
        {
            if (_cachedLogoBytes != null) return _cachedLogoBytes;

            // 1. Try Embedded Assembly Resource
            try
            {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                var resourceName = assembly.GetManifestResourceNames()
                    .FirstOrDefault(n => n.EndsWith("pasha_logo.png", StringComparison.OrdinalIgnoreCase));
                if (resourceName != null)
                {
                    using var stream = assembly.GetManifestResourceStream(resourceName);
                    if (stream != null)
                    {
                        using var ms = new MemoryStream();
                        stream.CopyTo(ms);
                        _cachedLogoBytes = ms.ToArray();
                        return _cachedLogoBytes;
                    }
                }
            }
            catch { }

            // 2. Try Disk Path
            string logoPath = GetLogoPath();
            if (!string.IsNullOrEmpty(logoPath) && File.Exists(logoPath))
            {
                try
                {
                    _cachedLogoBytes = File.ReadAllBytes(logoPath);
                    return _cachedLogoBytes;
                }
                catch { }
            }

            return null;
        }

        private static byte[]? _cachedHba1cBytes;
        private static byte[]? GetHba1cChartBytes()
        {
            if (_cachedHba1cBytes != null) return _cachedHba1cBytes;

            // 1. Try Embedded Assembly Resource
            try
            {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                var resourceName = assembly.GetManifestResourceNames()
                    .FirstOrDefault(n => n.EndsWith("hba1c_chart.png", StringComparison.OrdinalIgnoreCase));
                if (resourceName != null)
                {
                    using var stream = assembly.GetManifestResourceStream(resourceName);
                    if (stream != null)
                    {
                        using var ms = new MemoryStream();
                        stream.CopyTo(ms);
                        _cachedHba1cBytes = ms.ToArray();
                        return _cachedHba1cBytes;
                    }
                }
            }
            catch { }

            // 2. Try Disk Path
            string chartPath = GetHba1cChartPath();
            if (!string.IsNullOrEmpty(chartPath) && File.Exists(chartPath))
            {
                try
                {
                    _cachedHba1cBytes = File.ReadAllBytes(chartPath);
                    return _cachedHba1cBytes;
                }
                catch { }
            }

            return null;
        }

        private static string GetLogoPath()
        {
            string[] possiblePaths = new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pasha_logo.png"),
                Path.Combine(Directory.GetCurrentDirectory(), "pasha_logo.png"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "pasha_logo.png"),
                @"c:\Users\HP\Desktop\lab_templates\lab_templates\pasha_logo.png"
            };

            foreach (var p in possiblePaths)
            {
                if (File.Exists(p)) return p;
            }

            return "";
        }

        private static string GetHba1cChartPath()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string curDir = Directory.GetCurrentDirectory();
            string[] possiblePaths = new[]
            {
                Path.Combine(baseDir, "hba1c_chart.png"),
                Path.Combine(curDir, "hba1c_chart.png"),
                Path.Combine(baseDir, "..", "..", "..", "hba1c_chart.png"),
                Path.Combine(baseDir, "..", "..", "..", "..", "hba1c_chart.png"),
                Path.Combine(baseDir, "..", "..", "..", "..", "PathoLabProCSharp", "hba1c_chart.png"),
                Path.Combine(baseDir, "..", "..", "..", "..", "Published_Application", "hba1c_chart.png"),
                Path.Combine(baseDir, "..", "..", "..", "..", "dist", "hba1c_chart.png"),
                Path.Combine(curDir, "PathoLabProCSharp", "hba1c_chart.png"),
                Path.Combine(curDir, "Published_Application", "hba1c_chart.png"),
                Path.Combine(curDir, "dist", "hba1c_chart.png"),
                @"c:\Users\Hurmet Fatima\Downloads\lab_orignal-20261107T140201Z-1-001\lab_orignal\PathoLabProCSharp\hba1c_chart.png",
                @"c:\Users\Hurmet Fatima\Downloads\lab_orignal-20261107T140201Z-1-001\lab_orignal\Published_Application\hba1c_chart.png"
            };

            foreach (var p in possiblePaths)
            {
                try
                {
                    if (File.Exists(p)) return Path.GetFullPath(p);
                }
                catch { }
            }

            return "";
        }

        private static byte[]? _cachedLetterheadBytes;
        private static string? _cachedLetterheadBrand;
        private static byte[]? GetLetterheadBackgroundBytes() => GetLetterheadBgBytes();
        private static byte[]? GetLetterheadBgBytes()
        {
            string brand = PathoLabProCSharp.Data.DbInitializer.ResolveBrand();
            if (_cachedLetterheadBytes != null && _cachedLetterheadBrand == brand) return _cachedLetterheadBytes;

            string targetFileName = brand == "faseeh" ? "letterhead_bg_faseeh.jpg" : "letterhead_bg.jpg";

            // 1. Try Embedded Assembly Resource
            try
            {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                var resourceName = assembly.GetManifestResourceNames()
                    .FirstOrDefault(n => n.EndsWith(targetFileName, StringComparison.OrdinalIgnoreCase));
                if (resourceName != null)
                {
                    using var stream = assembly.GetManifestResourceStream(resourceName);
                    if (stream != null)
                    {
                        using var ms = new MemoryStream();
                        stream.CopyTo(ms);
                        _cachedLetterheadBytes = ms.ToArray();
                        _cachedLetterheadBrand = brand;
                        return _cachedLetterheadBytes;
                    }
                }
            }
            catch { }

            // 2. Try Disk Path
            string[] possiblePaths = new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, targetFileName),
                Path.Combine(Directory.GetCurrentDirectory(), targetFileName),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", targetFileName),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "PathoLabProCSharp", targetFileName),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "PathoLabProCSharp", targetFileName),
                @"c:\Users\Hurmet Fatima\Downloads\lab_orignal-20261107T140201Z-1-001\lab_orignal\PathoLabProCSharp\" + targetFileName
            };

            foreach (var p in possiblePaths)
            {
                if (File.Exists(p))
                {
                    try
                    {
                        _cachedLetterheadBytes = File.ReadAllBytes(p);
                        _cachedLetterheadBrand = brand;
                        return _cachedLetterheadBytes;
                    }
                    catch { }
                }
            }

            return null;
        }

        private static byte[]? _cachedFullBleedLetterheadBytes;
        private static string? _cachedFullBleedBrand;
        /// <summary>
        /// Crops the baked-in outer white padding from the letterhead image so the corner graphics,
        /// header, and footer reach edge-to-edge on full-bleed zero-margin printing.
        /// </summary>
        private static byte[]? GetFullBleedLetterheadBgBytes()
        {
            string brand = PathoLabProCSharp.Data.DbInitializer.ResolveBrand();
            if (_cachedFullBleedLetterheadBytes != null && _cachedFullBleedBrand == brand) return _cachedFullBleedLetterheadBytes;

            byte[]? raw = GetLetterheadBgBytes();
            if (raw == null || raw.Length == 0) return null;

            try
            {
                using var msIn = new MemoryStream(raw);
                using var src = new System.Drawing.Bitmap(msIn);
                int cropX = Math.Min(60, src.Width / 20);
                int cropY = Math.Min(64, src.Height / 20);
                var cropRect = new System.Drawing.Rectangle(
                    cropX,
                    cropY,
                    src.Width - (cropX * 2),
                    src.Height - (cropY * 2));

                using var cropped = src.Clone(cropRect, src.PixelFormat);
                using var msOut = new MemoryStream();
                cropped.Save(msOut, System.Drawing.Imaging.ImageFormat.Jpeg);
                _cachedFullBleedLetterheadBytes = msOut.ToArray();
                _cachedFullBleedBrand = brand;
                return _cachedFullBleedLetterheadBytes;
            }
            catch
            {
                return raw;
            }
        }

        public static string InferDepartment(TestTemplate template)
        {
            if (!string.IsNullOrWhiteSpace(template.Department) &&
                !template.Department.Equals("Clinical Laboratory", StringComparison.OrdinalIgnoreCase) &&
                !template.Department.Equals("Department of Chemical Pathology", StringComparison.OrdinalIgnoreCase))
            {
                return template.Department.Trim();
            }

            string name = (template.TestName ?? "").ToUpper();
            string code = (template.TestCode ?? "").ToUpper();

            if (name.Contains("CBC") || name.Contains("HAEMAT") || name.Contains("HEMAT") || name.Contains("BLOOD GROUP") || 
                name.Contains("ESR") || name.Contains("CROSS MATCH") || name.Contains("LEUKEMIA") || name.Contains("PT/INR") || 
                name.Contains("APTT") || name.Contains("COAGULATION") || name.Contains("PLATELET") || name.Contains("HEMOGLOBIN"))
                return "HAEMATOLOGY & COAGULATION";

            if (name.Contains("PCR") || name.Contains("COVID") || name.Contains("HBV DNA") || name.Contains("HCV RNA") || name.Contains("VIRUS"))
                return "MOLECULAR BIOLOGY (PCR)";

            if (name.Contains("ELISA") || name.Contains("HBSAG") || name.Contains("ANTI HCV") || name.Contains("HIV") || 
                name.Contains("TYPHIDOT") || name.Contains("WIDAL") || name.Contains("SEROLOGY") || name.Contains("IMMUNO") ||
                name.Contains("DENGUE") || name.Contains("MALARIA") || name.Contains("PREGNANCY"))
                return "SEROLOGY & IMMUNOLOGY";

            if (name.Contains("CULTURE") || name.Contains("SENSITIVITY") || name.Contains("GRAM") || name.Contains("AFB") || name.Contains("SPUTUM"))
                return "MICROBIOLOGY";

            if (name.Contains("URINE") || name.Contains("STOOL") || name.Contains("SEMEN") || name.Contains("FLUID"))
                return "CLINICAL PATHOLOGY & BODY FLUIDS";

            if (name.Contains("LIPID") || name.Contains("LFT") || name.Contains("RFT") || name.Contains("KFT") || 
                name.Contains("GLUCOSE") || name.Contains("SUGAR") || name.Contains("HBA1C") || name.Contains("CREATININE") || 
                name.Contains("UREA") || name.Contains("URIC") || name.Contains("CHOLESTEROL") || name.Contains("BILIRUBIN") ||
                name.Contains("ELECTROLYTES") || name.Contains("CALCIUM") || name.Contains("ENZYME") || name.Contains("TROPONIN") ||
                name.Contains("THYROID") || name.Contains("TSH") || name.Contains("T3") || name.Contains("T4") || name.Contains("HORMON"))
                return "CLINICAL BIOCHEMISTRY";

            if (!string.IsNullOrWhiteSpace(template.Department))
                return template.Department.Trim();

            return "CLINICAL BIOCHEMISTRY";
        }

        public static string GetSpecimenForTest(TestTemplate template)
        {
            if (!string.IsNullOrWhiteSpace(template.Comments) && template.Comments.StartsWith("Specimen:", StringComparison.OrdinalIgnoreCase))
            {
                return template.Comments.Trim();
            }

            string name = template.TestName ?? "";
            string dept = template.Department ?? "";

            if (name.Contains("SEMEN", StringComparison.OrdinalIgnoreCase)) return "Specimen: Fresh Semen (Lab Collection)";
            if (name.Contains("URINE", StringComparison.OrdinalIgnoreCase)) return "Specimen: Urine (Midstream Morning Sample)";
            if (name.Contains("STOOL", StringComparison.OrdinalIgnoreCase)) return "Specimen: Fresh Stool Sample";
            if (name.Contains("FASTING", StringComparison.OrdinalIgnoreCase) && name.Contains("GLUCOSE", StringComparison.OrdinalIgnoreCase))
                return "Specimen: Fluoride Plasma / Blood (8-10 Hrs Fasting)";
            if (name.Contains("RANDOM", StringComparison.OrdinalIgnoreCase) && name.Contains("GLUCOSE", StringComparison.OrdinalIgnoreCase))
                return "Specimen: Fluoride Plasma / Blood (Random)";
            if (name.Contains("HBA1C", StringComparison.OrdinalIgnoreCase) || name.Contains("CBC", StringComparison.OrdinalIgnoreCase) || name.Contains("BLOOD GROUP", StringComparison.OrdinalIgnoreCase) || name.Contains("ESR", StringComparison.OrdinalIgnoreCase) || name.Contains("CROSS MATCH", StringComparison.OrdinalIgnoreCase))
                return "Specimen: EDTA Whole Blood";
            if (dept.Contains("BIOCHEMISTRY", StringComparison.OrdinalIgnoreCase) || dept.Contains("CHEMICAL", StringComparison.OrdinalIgnoreCase) || dept.Contains("SEROLOGY", StringComparison.OrdinalIgnoreCase) || dept.Contains("IMMUNOLOGY", StringComparison.OrdinalIgnoreCase))
                return "Specimen: Serum";
            if (dept.Contains("HAEMATOLOGY", StringComparison.OrdinalIgnoreCase) || dept.Contains("HEMATOLOGY", StringComparison.OrdinalIgnoreCase))
                return "Specimen: EDTA Whole Blood";

            return "Specimen: Serum / Whole Blood";
        }

        public static bool IsFullPageMultiParamTest(TestTemplate template, int paramCount)
        {
            string code = (template.TestCode ?? "").Trim();
            string clean = Regex.Replace(CleanTestName(template.TestName), @"\s+", " ").Trim().ToUpperInvariant();

            // Dedicated single-page tests: no test must be printed above or below these.
            if (code == "117" || clean == "STOOL C/E" || clean == "STOOL COMPLETE EXAMINATION")
                return true;
            if (code == "115" || clean == "SEMEN ANALYSIS")
                return true;
            if (code == "114" || clean == "BLOOD GROUP & CROSS MATCH" || clean == "BLOOD GROUP AND CROSS MATCH")
                return true;

            return false;
        }

        // First-on-page tests: no test can be added above these, but tests can be added below them on the same page.
        public static bool StartsNewPageTest(TestTemplate template)
        {
            string code = (template.TestCode ?? "").Trim();
            string clean = Regex.Replace(CleanTestName(template.TestName), @"\s+", " ").Trim().ToUpperInvariant();

            if (code == "119" || clean.StartsWith("CBC"))
                return true;
            if (code == "120" || clean.Contains("URINE EXAMINATION") || clean == "URINE C/E" || clean == "URINE ROUTINE")
                return true;
            if (code == "109" || clean == "HBA1C" || clean == "HBA1C (GLYCATED HEMOGLOBIN)" || clean.StartsWith("HBA1C "))
                return true;

            return false;
        }

        /// <summary>
        /// Strips leading catalog numbers (e.g. '7 BLOOD GLUCOSE' -> 'BLOOD GLUCOSE', '104 SERUM ALKALINE PHOS' -> 'SERUM ALKALINE PHOS')
        /// so patients and doctors only see the clean medical investigation name.
        /// Preserves clinical duration parameters such as '24 Hrs. URINE CALCIUM' or '120 Min GLUCOSE'
        /// and parameters starting with special characters like '% ACTIVE MOTILITY', '(AD) ALKALINE PHOS', '# TOTAL CELL COUNT'.
        /// </summary>
        public static string CleanTestName(string? rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName)) return "";
            string trimmed = rawName.Trim();

            // Preserve clinical durations/timed parameters e.g. "24 Hrs", "120 Min", "60 Mins", "12 H", "30 Sec", "24h"
            if (Regex.IsMatch(trimmed, @"^\d+\s*(?:hrs?|hours?|mins?|minutes?|sec|seconds?|days?|wks?|weeks?|months?|yrs?|years?|h|m|s|d)\b", RegexOptions.IgnoreCase))
            {
                return trimmed;
            }

            // Strip test catalog numbers (e.g. "7 ", "104 ", "11 - ", "07. ")
            string cleaned = Regex.Replace(trimmed, @"^\d+\s*[-.)]?\s*", "");
            return string.IsNullOrWhiteSpace(cleaned) ? trimmed : cleaned;
        }

        /// <summary>
        /// Formats clean department banner headings as requested (e.g. 'Department of Chemistry', 'Department of Pathology', 'Department of Haematology')
        /// </summary>
        public static string FormatDepartmentBanner(string? rawDept)
        {
            if (string.IsNullOrWhiteSpace(rawDept)) return "Department of Pathology";
            string d = rawDept.Trim();
            if (d.StartsWith("Department of", StringComparison.OrdinalIgnoreCase))
                return d;

            if (d.Contains("BIOCHEM", StringComparison.OrdinalIgnoreCase) || d.Contains("CHEM", StringComparison.OrdinalIgnoreCase))
                return "Department of Chemistry";
            if (d.Contains("HAEMAT", StringComparison.OrdinalIgnoreCase) || d.Contains("HEMAT", StringComparison.OrdinalIgnoreCase))
                return "Department of Haematology";
            if (d.Contains("MICRO", StringComparison.OrdinalIgnoreCase))
                return "Department of Microbiology";
            if (d.Contains("SERO", StringComparison.OrdinalIgnoreCase))
                return "Department of Serology";
            if (d.Contains("HISTO", StringComparison.OrdinalIgnoreCase))
                return "Department of Histopathology";
            if (d.Contains("MOLEC", StringComparison.OrdinalIgnoreCase))
                return "Department of Molecular Biology";
            if (d.Contains("URINE", StringComparison.OrdinalIgnoreCase) || d.Contains("CLINICAL PATH", StringComparison.OrdinalIgnoreCase))
                return "Department of Clinical Pathology";

            return "Department of " + CultureInfo.CurrentCulture.TextInfo.ToTitleCase(d.ToLower());
        }

        /// <summary>
        /// Strips doctor degrees, qualifications, and honorific suffixes
        /// (e.g. 'Dr. Najaf Ali Pasha (M.B.B.S, M.Phil, Ph.D)' -> 'Dr. Najaf Ali Pasha',
        /// 'DR.NAJAF ALI PASHA ESQ.' -> 'DR. NAJAF ALI PASHA')
        /// </summary>
        public static string CleanDoctorName(string? rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName)) return "SELF";
            string cleaned = rawName.Trim();

            // 1. Remove parenthesized degrees e.g. "(M.B.B.S, M.Phil, Ph.D)" or "(FCPS)"
            cleaned = Regex.Replace(cleaned, @"\s*\([^)]*\)", "");

            // 2. Remove common degree suffixes after space or punctuation
            string degreePattern = @"\b(M\.?B\.?B\.?S\.?|F\.?C\.?P\.?S\.?|M\.?C\.?P\.?S\.?|M\.?Phil\.?|Ph\.?D\.?|M\.?D\.?|M\.?S\.?|B\.?D\.?S\.?|E\.?S\.?Q\.?|D\.?G\.?O\.?|D\.?C\.?H\.?|D\.?M\.?R\.?D\.?|F\.?R\.?C\.?S\.?|M\.?R\.?C\.?P\.?)\b";
            cleaned = Regex.Replace(cleaned, degreePattern, "", RegexOptions.IgnoreCase);

            // 3. Clean up leftover punctuation (trailing/leading commas, periods, hyphens, semicolons, extra spaces)
            cleaned = Regex.Replace(cleaned, @"[,;:\-\s]+$", "");
            cleaned = Regex.Replace(cleaned, @"\s{2,}", " ");
            cleaned = cleaned.Trim();

            return string.IsNullOrWhiteSpace(cleaned) ? "SELF" : cleaned;
        }

        /// <summary>
        /// Collapses any line breaks or repeated whitespace into a single clean line.
        /// </summary>
        public static string NormalizeSingleLine(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            return Regex.Replace(text.Trim(), @"\s*[\r\n]+\s*", " ");
        }

        /// <summary>
        /// Measures approximate width in points for Arial text using per-glyph proportions.
        /// Includes a slight safety margin so QuestPDF never wraps onto a second line.
        /// </summary>
        public static float MeasureArialWidthPt(string? text, float fontSize, bool isBold = false)
        {
            if (string.IsNullOrEmpty(text)) return 0f;

            float units = 0f;
            foreach (char ch in text)
            {
                units += ch switch
                {
                    'W' or 'M' or '@' or '%' => 0.90f,
                    'w' or 'm' => 0.78f,
                    'I' or 'i' or 'l' or 'j' or '!' or '|' or '.' or ',' or ':' or ';' or '\'' => 0.30f,
                    'f' or 't' or 'r' or ' ' or '-' or '(' or ')' or '[' or ']' or '/' or '\\' => 0.34f,
                    'J' => 0.50f,
                    'E' or 'F' or 'L' or 'P' or 'T' or 'S' or 'Z' => 0.63f,
                    >= 'A' and <= 'Z' => 0.72f,
                    >= '0' and <= '9' => 0.56f,
                    '+' or '=' or '<' or '>' or '#' or '&' => 0.60f,
                    _ => 0.55f
                };
            }

            float boldMultiplier = isBold ? 1.07f : 1.00f;
            float safetyMargin = 1.06f;
            return units * fontSize * boldMultiplier * safetyMargin;
        }

        /// <summary>
        /// Dynamically scales font size based on text length and available width:
        /// short text receives a larger, comfortable font size while longer text smoothly
        /// scales down so every string stays strictly on ONE single line without wrapping.
        /// </summary>
        public static float FitFontSize(string? text, float maxWidthPt, float maxFontSize, float minFontSize = 4.0f, bool isBold = false)
        {
            if (string.IsNullOrWhiteSpace(text) || maxWidthPt <= 0f) return maxFontSize;

            float widthAtMax = MeasureArialWidthPt(text, maxFontSize, isBold);
            if (widthAtMax <= maxWidthPt * 0.65f) return maxFontSize;

            // Smoothly taper between 65% and 100% column utilization so medium-long text steps down cleanly
            if (widthAtMax <= maxWidthPt)
            {
                float fillRatio = (widthAtMax - (maxWidthPt * 0.65f)) / (maxWidthPt * 0.35f);
                float tapered = maxFontSize - (fillRatio * Math.Min(1.2f, maxFontSize * 0.12f));
                return Math.Max(minFontSize, (float)Math.Floor(tapered * 10f) / 10f);
            }

            float scaled = maxFontSize * (maxWidthPt / widthAtMax);
            float rounded = (float)Math.Floor(scaled * 10f) / 10f;
            return Math.Max(minFontSize, rounded);
        }

        /// <summary>
        /// Renders a label + value strictly on a single line within colWidthPt.
        /// Short text renders larger for effortless readability; long text dynamically scales down
        /// (first value, then label if needed) so it never wraps onto a second line.
        /// </summary>
        private static void ComposeSingleLineField(
            ColumnDescriptor col,
            string label,
            float labelMaxSize,
            string value,
            float valueMaxSize,
            float colWidthPt,
            bool valueBold = false,
            string valueColor = "#000000",
            float topPadding = 1.8f)
        {
            string cleanVal = NormalizeSingleLine(value);
            if (string.IsNullOrEmpty(cleanVal)) cleanVal = "-";

            float combinedAtMax = MeasureArialWidthPt(label, labelMaxSize, true) +
                                  MeasureArialWidthPt(cleanVal, valueMaxSize, valueBold) + 2f;

            float labelSize = labelMaxSize;
            float valSize;

            if (combinedAtMax <= colWidthPt * 0.72f)
            {
                // Short value -> full large font size
                valSize = valueMaxSize;
            }
            else if (combinedAtMax <= colWidthPt)
            {
                // Medium text -> gentle step down to keep breathing room
                float ratio = (combinedAtMax - colWidthPt * 0.72f) / (colWidthPt * 0.28f);
                valSize = Math.Max(4.0f, (float)Math.Floor((valueMaxSize - ratio * 0.9f) * 10f) / 10f);
                if (ratio > 0.65f && labelSize > 8.2f)
                    labelSize = Math.Max(7.8f, labelMaxSize - 0.5f);
            }
            else
            {
                // Long text -> shrink value (and scale label modestly) to guarantee 100% single line
                float labelWidth = MeasureArialWidthPt(label, labelSize, isBold: true);
                float availForVal = colWidthPt - labelWidth - 2f;
                valSize = FitFontSize(cleanVal, availForVal, valueMaxSize, 3.8f, valueBold);

                if (valSize < 7.0f)
                {
                    labelSize = Math.Max(6.8f, Math.Min(labelMaxSize, valSize + 0.6f));
                    labelWidth = MeasureArialWidthPt(label, labelSize, isBold: true);
                    availForVal = colWidthPt - labelWidth - 2f;
                    valSize = FitFontSize(cleanVal, availForVal, valueMaxSize, 3.6f, valueBold);
                }

                // Final safety clamp: ensure total combined width strictly < colWidthPt
                float totalW = MeasureArialWidthPt(label, labelSize, true) + MeasureArialWidthPt(cleanVal, valSize, valueBold) + 2f;
                if (totalW > colWidthPt && totalW > 0f)
                {
                    float factor = (colWidthPt - 1f) / totalW;
                    labelSize = Math.Max(4.5f, (float)Math.Floor(labelSize * factor * 10f) / 10f);
                    valSize = Math.Max(3.5f, (float)Math.Floor(valSize * factor * 10f) / 10f);
                }
            }

            var item = topPadding > 0f ? col.Item().PaddingTop(topPadding) : col.Item();
            item.Text(t =>
            {
                t.Span(label).Bold().FontSize(labelSize).LineHeight(1.0f).FontColor("#000000");
                var valSpan = t.Span(cleanVal).FontSize(valSize).LineHeight(1.0f).FontColor(valueColor);
                if (valueBold) valSpan.Bold();
            });
        }

        public string GenerateTestReportPdf(TestOrder order, Patient patient, TestTemplate template, List<TestResult> results, LabSettings lab, string outputPath, bool letterheadOnly = false, bool fullPageZeroMargin = true, bool useClient85x115 = false)
        {
            return GenerateMultiTestReportPdf(order, patient, new List<TestTemplate> { template }, results, lab, outputPath, letterheadOnly, fullPageZeroMargin, useClient85x115);
        }

        public string GenerateReceiptPdf(TestOrder order, Patient patient, TestTemplate template, LabSettings lab, string outputPath, bool letterheadOnly = false, bool fullPageZeroMargin = true, bool useClient85x115 = false)
        {
            return GenerateMultiTestReceiptPdf(order, patient, new List<TestTemplate> { template }, lab, outputPath, letterheadOnly, fullPageZeroMargin, useClient85x115);
        }

        public static string FormatCleanAddress(LabSettings lab)
        {
            string raw = lab.Address ?? "";
            string cleaned = Regex.Replace(raw, @"[\r\n]+", ", ").Trim().TrimEnd(',');

            if (string.IsNullOrWhiteSpace(cleaned) || cleaned.Equals("Degree college road", StringComparison.OrdinalIgnoreCase))
            {
                return "Degree College Road, Near Ali Hospital, Chiniot";
            }

            if (!cleaned.Contains("Chiniot", StringComparison.OrdinalIgnoreCase))
            {
                cleaned += ", Near Ali Hospital, Chiniot";
            }

            return cleaned;
        }

        private static void ComposePashaHeader(IContainer container, LabSettings lab, string logoPath)
        {
            var textDark = "#1A202C";

            container.Column(col =>
            {
                col.Item().Row(row =>
                {
                    // Left Column: Pasha Lab
                    row.RelativeItem(3.4f).Column(c =>
                    {
                        c.Item().Text(lab.LabName ?? "Pasha Lab")
                            .FontFamily("Arial").Bold().FontSize(22).FontColor("#000000");

                        c.Item().PaddingTop(3).Row(r =>
                        {
                            r.AutoItem().Text("📞 ").FontSize(9);
                            r.RelativeItem().Text(lab.Phone ?? "0322-7821322").Bold().FontSize(9).FontColor(textDark);
                        });

                        c.Item().PaddingTop(2).Row(r =>
                        {
                            r.AutoItem().Text("📍 ").FontSize(9);
                            r.RelativeItem().Text(FormatCleanAddress(lab))
                                .FontSize(8.5f).FontColor(textDark).LineHeight(1.15f);
                        });
                    });

                    // Center Column: Circular Logo
                    row.RelativeItem(1.6f).AlignCenter().Column(c =>
                    {
                        byte[]? logoBytes = GetLogoBytes();
                        if (logoBytes != null && logoBytes.Length > 0)
                        {
                            c.Item().Width(72).Height(72).Image(logoBytes);
                        }
                        else if (!string.IsNullOrEmpty(logoPath) && File.Exists(logoPath))
                        {
                            c.Item().Width(72).Height(72).Image(logoPath);
                        }
                        else
                        {
                            c.Item().Width(72).Height(72).Border(1.5f).BorderColor("#000000")
                                .AlignCenter().AlignMiddle().Text("PASHA LAB\nLOGO").Bold().FontSize(8).FontColor("#000000");
                        }
                    });

                    // Right Column: Pasha Medical Centre & Consultant Doctor
                    row.RelativeItem(5.0f).Column(c =>
                    {
                        c.Item().AlignRight().Text("PASHA MEDICAL CENTRE")
                            .FontFamily("Arial").Bold().FontSize(12f).FontColor("#000000");

                        c.Item().AlignRight().Text("Consultant Physician")
                            .Bold().FontSize(8.5f).FontColor("#000000");

                        c.Item().AlignRight().Text(lab.ConsultantName ?? "Dr. Najaf Ali Pasha")
                            .Bold().FontSize(12f).FontColor("#000000");

                        c.Item().AlignRight().Text("M.B.B.S (PB), FCPS (Medicine)")
                            .Bold().FontSize(8.5f).FontColor("#2D3748");

                        c.Item().AlignRight().Text("Ex-Consultant Physician DHQ Hospital Chiniot")
                            .FontSize(7.5f).FontColor("#4A5568");

                        c.Item().AlignRight().Text("Fellow Gastroentrology & Hepatology Dept. Faisalabad")
                            .FontSize(7.5f).FontColor("#4A5568");

                        c.Item().AlignRight().Text("MEDICAL SPECIALIST")
                            .Bold().FontSize(8f).FontColor("#000000");

                        c.Item().AlignRight().Text("Specialist in Internal Medicine, Diabetes Gastroentrology")
                            .Italic().FontSize(7.5f).FontColor("#4A5568");
                    });
                });

                // Crisp Black Header Divider
                col.Item().PaddingTop(6).LineHorizontal(2).LineColor("#000000");
            });
        }

        public static string FormatConsistentDate(string? rawDate)
        {
            if (string.IsNullOrWhiteSpace(rawDate) || rawDate.Equals("Pending", StringComparison.OrdinalIgnoreCase))
                return "Pending";

            DateTime parsed;
            string[] formats = new[]
            {
                "dd/MM/yyyy", "dd/MM/yyyy hh:mm tt", "dd/MM/yyyy HH:mm",
                "dd-MMM-yyyy", "dd-MMM-yyyy hh:mm tt", "dd-MMM-yyyy HH:mm",
                "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss", "MM/dd/yyyy", "d/M/yyyy"
            };

            if (DateTime.TryParseExact(rawDate, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed) ||
                DateTime.TryParse(rawDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed) ||
                DateTime.TryParse(rawDate, CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed))
            {
                return parsed.ToString("dd/MM/yyyy");
            }

            var m = Regex.Match(rawDate, @"(\d{1,2})[-/](\w{3}|\d{1,2})[-/](\d{2,4})");
            if (m.Success && DateTime.TryParse(m.Value, out parsed))
            {
                return parsed.ToString("dd/MM/yyyy");
            }

            return rawDate;
        }

        public static string FormatPatientAge(string? rawAge)
        {
            if (string.IsNullOrWhiteSpace(rawAge)) return "-";
            string age = rawAge.Trim();
            if (age == "-") return "-";

            // If pure number (e.g. "45"), default to Years "45 Y"
            if (int.TryParse(age, out int numericAge))
            {
                return $"{numericAge} Y";
            }

            // Match patterns like "25Y", "6M", "15D", "12H" (case insensitive)
            // or full words like "25 Years", "6 Months", "15 Days", "12 Hours"
            var matches = Regex.Matches(age, @"(?<num>\d+)\s*(?<unit>[YyMmDdHh]|Years?|Months?|Days?|Hours?)", RegexOptions.IgnoreCase);
            if (matches.Count > 0)
            {
                var formattedParts = new List<string>();
                foreach (Match m in matches)
                {
                    string num = m.Groups["num"].Value;
                    string u = m.Groups["unit"].Value.Trim().ToUpper();
                    char unitChar = u[0];
                    string unitAbbr = unitChar switch
                    {
                        'Y' => "Y",
                        'M' => "M",
                        'D' => "D",
                        'H' => "H",
                        _ => "Y"
                    };
                    formattedParts.Add($"{num} {unitAbbr}");
                }
                return string.Join(" ", formattedParts);
            }

            return age;
        }

        public static string BuildLabQrData(LabSettings? lab)
        {
            bool isFaseeh = string.Equals(PathoLabProCSharp.Data.DbInitializer.ResolveBrand(), "faseeh", StringComparison.OrdinalIgnoreCase);

            if (isFaseeh)
            {
                string fLabName = (lab != null && !string.IsNullOrWhiteSpace(lab.LabName) &&
                    !lab.LabName.Contains("Pasha", StringComparison.OrdinalIgnoreCase))
                    ? lab.LabName.Trim()
                    : "Faseeh Lab Diagnostic Centre";

                string fLabAddress = (lab != null && !string.IsNullOrWhiteSpace(lab.Address) &&
                    !lab.Address.Contains("Degree College", StringComparison.OrdinalIgnoreCase))
                    ? FormatCleanAddress(lab)
                    : "Tehseel Road, Opp Midrissa -Tul-Banat, Chiniot.";

                string fLabPhone = (lab != null && !string.IsNullOrWhiteSpace(lab.Phone))
                    ? lab.Phone.Trim()
                    : "0322-7821322 - 0300-7713504";

                return $"LAB:{fLabName}\nADDR:{fLabAddress}\nPH:{fLabPhone}";
            }

            string labName = "Pasha Labs & Pasha Medical Centre";
            if (lab != null && !string.IsNullOrWhiteSpace(lab.LabName) && 
                !lab.LabName.Equals("Pasha Lab", StringComparison.OrdinalIgnoreCase) &&
                !lab.LabName.Equals("Pasha Lab & Pasha Medical Centre", StringComparison.OrdinalIgnoreCase))
            {
                labName = lab.LabName.Trim();
            }

            string labAddress = "Degree College Road, Near Ali Hospital, Chiniot";
            if (lab != null && !string.IsNullOrWhiteSpace(lab.Address) && !lab.Address.Contains("Sargodha", StringComparison.OrdinalIgnoreCase))
            {
                labAddress = FormatCleanAddress(lab);
            }

            string labPhone = "0322-7821322";
            if (lab != null && !string.IsNullOrWhiteSpace(lab.Phone) && 
                !lab.Phone.Contains("047-") && !lab.Phone.Contains("0300-"))
            {
                labPhone = lab.Phone.Trim();
            }

            return $"Lab: {labName}\nAddress: {labAddress}\nContact: {labPhone}";
        }

        /// <summary>
        /// Renders a clean two-line stacked cell (Regular Label on top, 11pt dynamic single-line Value directly below)
        /// with selective Bold styling for Patient Name, S/O D/O W/O, and Referred By.
        /// </summary>
        private static void ComposeStackedField(
            ColumnDescriptor col,
            string label,
            float labelMaxSize,
            string value,
            float valueMaxSize,
            float colWidthPt,
            bool valueBold = false,
            string valueColor = "#000000",
            bool allowEmpty = false,
            float topPadding = 2.0f,
            float? forcedValueSize = null)
        {
            string cleanLabel = NormalizeSingleLine(label);
            string cleanVal = NormalizeSingleLine(value);

            float lblSize = FitFontSize(cleanLabel, colWidthPt, labelMaxSize, 6.0f, isBold: false);
            var lblItem = topPadding > 0f ? col.Item().PaddingTop(topPadding) : col.Item();
            lblItem.Text(cleanLabel).FontSize(lblSize).LineHeight(1.0f).FontColor("#374151");

            if (string.IsNullOrEmpty(cleanVal))
            {
                if (!allowEmpty)
                {
                    var dashText = col.Item().PaddingTop(0.5f).Text("-").FontSize(forcedValueSize ?? valueMaxSize).LineHeight(1.0f).FontColor(valueColor);
                    if (valueBold) dashText.Bold();
                }
                return;
            }

            float valSize = forcedValueSize ?? FitExactSingleLineSize(cleanVal, colWidthPt, valueMaxSize, 4.2f, valueBold);
            var valText = col.Item().PaddingTop(0.5f).Text(cleanVal).FontSize(valSize).LineHeight(1.0f).FontColor(valueColor);
            if (valueBold) valText.Bold();
        }

        private static float FitExactSingleLineSize(string text, float colWidthPt, float targetSize = 11.0f, float minSize = 4.2f, bool isBold = false)
        {
            string clean = NormalizeSingleLine(text);
            if (string.IsNullOrEmpty(clean) || colWidthPt <= 0f) return targetSize;
            float measuredAtTarget = MeasureArialWidthPt(clean, targetSize, isBold);
            return measuredAtTarget <= colWidthPt
                ? targetSize
                : Math.Max(minSize, (float)Math.Floor((targetSize * (colWidthPt / measuredAtTarget)) * 10f) / 10f);
        }

        public static string FormatShortOrderNo(string? rawOrderNo, int fallbackId = 0)
        {
            if (string.IsNullOrWhiteSpace(rawOrderNo))
                return fallbackId > 0 ? $"ORD-{1000 + fallbackId}" : "ORD-1001";

            string trimmed = rawOrderNo.Trim();
            // Shorten legacy long format e.g. "ORD20261121125602094_932c" -> "ORD-932C"
            var legacyMatch = Regex.Match(trimmed, @"^ORD\d{12,}_([A-Za-z0-9]+)$", RegexOptions.IgnoreCase);
            if (legacyMatch.Success)
                return $"ORD-{legacyMatch.Groups[1].Value.ToUpper()}";

            if (trimmed.Length > 15 && trimmed.Contains('_'))
            {
                string suffix = trimmed.Split('_')[^1];
                if (!string.IsNullOrWhiteSpace(suffix))
                    return $"ORD-{suffix.ToUpper()}";
            }

            return trimmed;
        }

        private static string FormatAgeWithParen(string? rawAge)
        {
            string formatted = FormatPatientAge(rawAge);
            if (formatted == "-" || string.IsNullOrWhiteSpace(formatted)) return "-";

            // Convert "22 Y", "6 M", "15 D", "18 H" -> "22(Y)", "6(M)", "15(D)", "18(H)"
            var replaced = Regex.Replace(formatted, @"(\d+)\s*([YMDH])\b", "$1($2)");
            return replaced;
        }

        private static string FormatTemplateDateTime(string? rawDate, string? rawTime = null)
        {
            if (string.IsNullOrWhiteSpace(rawDate) || rawDate.Equals("Pending", StringComparison.OrdinalIgnoreCase))
                return "Pending";

            string[] formats = new[]
            {
                "dd/MM/yyyy hh:mm tt", "dd/MM/yyyy HH:mm", "dd-MMM-yyyy hh:mm tt", "dd-MMM-yyyy HH:mm",
                "dd/MM/yyyy", "dd-MMM-yyyy", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd", "MM/dd/yyyy", "d/M/yyyy"
            };

            string combined = rawDate.Trim();
            bool rawHasTime = combined.Contains(":");
            bool timeHasClock = !string.IsNullOrWhiteSpace(rawTime) && rawTime.Contains(":");

            if (!rawHasTime && timeHasClock)
            {
                combined = $"{combined} {rawTime!.Trim()}";
            }

            if (DateTime.TryParseExact(combined, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ||
                DateTime.TryParse(combined, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed) ||
                DateTime.TryParse(combined, CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed))
            {
                if (rawHasTime || timeHasClock)
                    return parsed.ToString("dd-MMM-yyyy hh:mm tt", CultureInfo.InvariantCulture);
                return parsed.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture);
            }

            return FormatConsistentDate(rawDate);
        }

        private static void ComposePatientBar(IContainer container, Patient patient, TestOrder order, string qrData, bool isReceipt = false, LabSettings? lab = null, float printableWidth = 554f)
        {
            // Scannable Lab Verification QR Code (Name, Address, Contact info)
            string effectiveQrData = !string.IsNullOrWhiteSpace(qrData) ? qrData : BuildLabQrData(lab);
            byte[] qrBytes = QrCodeHelper.GenerateQrBmp(effectiveQrData, scale: 3);

            string patientNameStr = string.IsNullOrWhiteSpace(patient.Name) ? "-" : patient.Name.Trim();
            string relNameStr = string.IsNullOrWhiteSpace(patient.RelationName) ? "-" : patient.RelationName.Trim();
            string ageDisplay = FormatAgeWithParen(patient.Age);
            string genderStr = string.IsNullOrWhiteSpace(patient.Gender) ? "Male" : patient.Gender.Trim();

            string patientNoStr = string.IsNullOrWhiteSpace(patient.PatientNo) ? "-" : patient.PatientNo.Trim();
            string phoneStr = string.IsNullOrWhiteSpace(patient.Phone) ? "-" : patient.Phone.Trim();
            string collectionDisplay = FormatTemplateDateTime(order.SamplingDate, order.CollectionTime);
            string performedDisplay = FormatTemplateDateTime(order.ReportDate, order.ReportingTime);

            string cleanDoctor = CleanDoctorName(order.ReferredBy).ToUpper();
            string shortOrderNo = FormatShortOrderNo(!string.IsNullOrWhiteSpace(order.OrderNo) ? order.OrderNo : order.TrNo, order.Id);

            // Clean 3-Column Stacked 11pt Demographics + Right QR Code
            // Extra Col 3 width (4.2f) ensures long doctor names fit cleanly at 11pt Bold matching Patient Name.
            float relPool = printableWidth - 64f;
            float col1Width = (relPool * (3.0f / 10.0f)) - 6f;
            float col2Width = (relPool * (2.8f / 10.0f)) - 6f;
            float col3Width = (relPool * (4.2f / 10.0f)) - 6f;

            // Synchronize Patient Name & Referred By Doctor font size so both always render at identical bold size
            float patFitSize = FitExactSingleLineSize(patientNameStr, col1Width, 11.0f, 4.2f, isBold: true);
            float docFitSize = FitExactSingleLineSize(cleanDoctor, col3Width, 11.0f, 4.2f, isBold: true);
            float syncedNameSize = Math.Min(patFitSize, docFitSize);

            container
                .PaddingBottom(3f)
                .BorderTop(0.6f)
                .BorderBottom(0.6f)
                .BorderColor("#CBD5E1")
                .PaddingTop(4f)
                .PaddingBottom(4f)
                .Row(row =>
            {
                // Column 1: Patient Name (Bold), S/O D/O W/O (Bold), Age (Normal), Sex (Normal)
                row.RelativeItem(3.0f).PaddingRight(6).Column(c =>
                {
                    ComposeStackedField(c, "Patient Name:", 8.2f, patientNameStr, 11.0f, col1Width, valueBold: true, topPadding: 0f, forcedValueSize: syncedNameSize);
                    ComposeStackedField(c, "S/O, D/O, W/O:", 8.2f, relNameStr, 11.0f, col1Width, valueBold: true);
                    ComposeStackedField(c, "Age:", 8.2f, ageDisplay, 11.0f, col1Width, valueBold: false);
                    ComposeStackedField(c, "Sex:", 8.2f, genderStr, 11.0f, col1Width, valueBold: false);
                });

                // Column 2: Patient ID (Normal), Phone (Normal), Sampling Date (Normal), Reporting Date (Normal)
                row.RelativeItem(2.8f).PaddingRight(6).Column(c =>
                {
                    ComposeStackedField(c, "Patient ID:", 8.2f, patientNoStr, 11.0f, col2Width, valueBold: false, topPadding: 0f);
                    ComposeStackedField(c, "Phone:", 8.2f, phoneStr, 11.0f, col2Width, valueBold: false);
                    ComposeStackedField(c, "Sampling Date:", 8.2f, collectionDisplay, 11.0f, col2Width, valueBold: false);
                    ComposeStackedField(c, "Reporting Date:", 8.2f, performedDisplay, 11.0f, col2Width, valueBold: false);
                });

                // Column 3: Referred By (Bold, same size as Patient Name), Order No (Short, Normal), Report Status (Normal)
                row.RelativeItem(4.2f).PaddingRight(6).Column(c =>
                {
                    ComposeStackedField(c, "Referred By:", 8.2f, cleanDoctor, 11.0f, col3Width, valueBold: true, topPadding: 0f, forcedValueSize: syncedNameSize);
                    ComposeStackedField(c, "Order No:", 8.2f, shortOrderNo, 11.0f, col3Width, valueBold: false);
                    ComposeStackedField(c, "Report Status:", 8.2f, "Final / Verified", 11.0f, col3Width, valueBold: false, valueColor: "#16A34A");
                });

                // Column 4: Clean Square QR Code on Right
                row.ConstantItem(64).AlignRight().AlignMiddle().Width(58).Height(58).Image(qrBytes);
            });
        }

        private static void ComposeSemenAnalysisReport(
            ColumnDescriptor testCol,
            TestTemplate template,
            List<TestResult> templateResults,
            TestOrder order,
            Patient patient,
            int testIndex = 0)
        {
            string GetVal(string key, string fallback = "-")
            {
                var item = templateResults.FirstOrDefault(r =>
                    r.ParamName.Equals(key, StringComparison.OrdinalIgnoreCase) ||
                    r.ParamName.StartsWith(key + " ", StringComparison.OrdinalIgnoreCase) ||
                    r.ParamName.StartsWith(key + ":", StringComparison.OrdinalIgnoreCase) ||
                    r.ParamName.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0);
                if (item != null && !string.IsNullOrWhiteSpace(item.ResultValue))
                    return item.ResultValue.Trim();

                var p = template.Parameters.FirstOrDefault(x =>
                    x.ParamName.Equals(key, StringComparison.OrdinalIgnoreCase) ||
                    x.ParamName.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0);
                return !string.IsNullOrWhiteSpace(p?.DefaultVal) ? p.DefaultVal.Trim() : fallback;
            }

            // 1. Title Banner
            string titleText = testIndex > 0 ? $"{testIndex}. SEMEN ANALYSIS" : "SEMEN ANALYSIS";
            testCol.Item().PaddingTop(6).PaddingBottom(2).AlignCenter().Text(titleText)
                .Bold().FontSize(11.5f).FontColor("#000000").LetterSpacing(0.08f);

            testCol.Item().LineHorizontal(1.2f).LineColor("#000000");

            // 2. Collection Details
            string collTime = order.SamplingDate ?? DateTime.Now.ToString("hh:mm tt");
            if (collTime.Contains(" "))
            {
                var parts = collTime.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && (parts[^1].Equals("AM", StringComparison.OrdinalIgnoreCase) || parts[^1].Equals("PM", StringComparison.OrdinalIgnoreCase)))
                {
                    collTime = $"{parts[^2]} {parts[^1]}";
                }
            }

            string typeVal = GetVal("Type", "MANUAL").ToUpper();
            string placeVal = GetVal("Place of Collection", "LAB").ToUpper();
            string broughtByVal = GetVal("Brought By", "SELF").ToUpper();

            testCol.Item().PaddingVertical(4).Row(r =>
            {
                r.RelativeItem(1.1f).PaddingRight(6).Column(c =>
                {
                    ComposeSingleLineField(c, "TIME OF COLLECTION:   ", 8.8f, collTime, 8.8f, 295f, valueBold: true, topPadding: 0f);
                    ComposeSingleLineField(c, "PLACE OF COLLECTION:   ", 8.8f, placeVal, 8.8f, 295f, valueBold: true, topPadding: 2f);
                });

                r.RelativeItem(0.9f).Column(c =>
                {
                    ComposeSingleLineField(c, "TYPE:   ", 8.8f, typeVal, 8.8f, 245f, valueBold: true, topPadding: 0f);
                    ComposeSingleLineField(c, "BROUGHT BY:   ", 8.8f, broughtByVal, 8.8f, 245f, valueBold: true, topPadding: 2f);
                });
            });

            // 3. PHYSICAL EXAMINATION
            testCol.Item().PaddingTop(2).LineHorizontal(0.8f).LineColor("#000000");
            testCol.Item().PaddingVertical(2).AlignCenter().Text("PHYSICAL EXAMINATION")
                .Bold().FontSize(9.5f).FontColor("#000000").LetterSpacing(0.06f);
            testCol.Item().LineHorizontal(0.8f).LineColor("#000000");

            string quantityVal = GetVal("Quantity", "02").ToUpper();
            if (!quantityVal.EndsWith("ML", StringComparison.OrdinalIgnoreCase)) quantityVal += " ML";
            string colourVal = GetVal("Colour", "CREAMY WHITE").ToUpper();
            string reactionVal = GetVal("Reaction", "ALKALINE").ToUpper();
            string consistencyVal = GetVal("Consistency", "THIN").ToUpper();
            string odourVal = GetVal("Odour", "-").ToUpper();
            string liqVal = GetVal("Liquefaction", "30").ToUpper();
            if (!liqVal.EndsWith("MINS", StringComparison.OrdinalIgnoreCase) && !liqVal.EndsWith("MINUTES", StringComparison.OrdinalIgnoreCase) && !liqVal.EndsWith("MINTHS", StringComparison.OrdinalIgnoreCase)) liqVal += " MINS";

            testCol.Item().PaddingVertical(4).Row(r =>
            {
                r.RelativeItem(1f).PaddingRight(6).Column(c =>
                {
                    ComposeSingleLineField(c, "QUANTITY:   ", 8.8f, quantityVal, 8.8f, 256f, valueBold: true, topPadding: 0f);
                    ComposeSingleLineField(c, "REACTION:   ", 8.8f, reactionVal, 8.8f, 256f, valueBold: true, topPadding: 2f);
                    ComposeSingleLineField(c, "ODOUR:   ", 8.8f, odourVal, 8.8f, 256f, valueBold: true, topPadding: 2f);
                });

                r.RelativeItem(1.1f).Column(c =>
                {
                    ComposeSingleLineField(c, "COLOUR:   ", 8.8f, colourVal, 8.8f, 286f, valueBold: true, topPadding: 0f);
                    ComposeSingleLineField(c, "CONSISTENCY:   ", 8.8f, consistencyVal, 8.8f, 286f, valueBold: true, topPadding: 2f);
                    ComposeSingleLineField(c, "LIQUEFACTION TIME:   ", 8.8f, liqVal, 8.8f, 286f, valueBold: true, topPadding: 2f);
                });
            });

            // 4. MICROSCOPIC EXAMINATION
            testCol.Item().PaddingTop(2).LineHorizontal(0.8f).LineColor("#000000");
            testCol.Item().PaddingVertical(2).AlignCenter().Text("MICROSCOPIC EXAMINATION")
                .Bold().FontSize(9.5f).FontColor("#000000").LetterSpacing(0.06f);
            testCol.Item().LineHorizontal(0.8f).LineColor("#000000");

            // Total Sperm Count
            string countVal = GetVal("Total Sperm Count", "35");
            testCol.Item().PaddingVertical(4).Row(r =>
            {
                r.ConstantItem(150).Text("TOTAL SPERM COUNT").Bold().FontSize(8.8f).FontColor("#000000");
                string countDisplay = countVal.Contains("MILLION", StringComparison.OrdinalIgnoreCase) ? countVal : $"{countVal} MILLIONS/ML";
                r.AutoItem().Text(countDisplay).Bold().FontSize(10f).FontColor("#000000");
                r.RelativeItem().AlignRight().Text("[NORMAL 40 - 100 MILLION/ML]").FontSize(8.5f).FontColor("#000000");
            });

            // Motility Header & 4 breakdown values
            string activeVal = GetVal("Active", "10");
            string sluggishVal = GetVal("Sluggish", "65");
            string deadVal = GetVal("Dead", "25");
            string abnormalVal = GetVal("Abnormal", "18");

            testCol.Item().PaddingTop(2).Text("MOTILITY:").Bold().FontSize(8.8f).FontColor("#000000");

            testCol.Item().PaddingVertical(2).Row(r =>
            {
                r.RelativeItem().Row(ir =>
                {
                    ir.ConstantItem(85).Text("ACTIVE").Bold().FontSize(8.8f).FontColor("#000000");
                    ir.RelativeItem().PaddingLeft(6).Text($"{activeVal} %").Bold().FontSize(9.5f).FontColor("#000000");
                });
                r.RelativeItem().Row(ir =>
                {
                    ir.ConstantItem(85).Text("SLUGGISH").Bold().FontSize(8.8f).FontColor("#000000");
                    ir.RelativeItem().PaddingLeft(6).Text($"{sluggishVal} %").Bold().FontSize(9.5f).FontColor("#000000");
                });
            });

            testCol.Item().PaddingVertical(2).Row(r =>
            {
                r.RelativeItem().Row(ir =>
                {
                    ir.ConstantItem(85).Text("DEAD").Bold().FontSize(8.8f).FontColor("#000000");
                    ir.RelativeItem().PaddingLeft(6).Text($"{deadVal} %").Bold().FontSize(9.5f).FontColor("#000000");
                });
                r.RelativeItem().Row(ir =>
                {
                    ir.ConstantItem(85).Text("ABNORMAL").Bold().FontSize(8.8f).FontColor("#000000");
                    ir.RelativeItem().PaddingLeft(6).Text($"{abnormalVal} %").Bold().FontSize(9.5f).FontColor("#000000");
                });
            });

            // Morphology: Head of Sperm
            string headMicro = GetVal("Head: Micro", "08");
            string headMacro = GetVal("Head: Macro", "07");
            string headDouble = GetVal("Head: Double", "00");
            string headPointed = GetVal("Head: Pointed", "00");

            testCol.Item().PaddingTop(4).Row(r =>
            {
                r.ConstantItem(140).Text("HEAD OF SPERM").Bold().FontSize(8.8f).FontColor("#000000");
                r.RelativeItem().Row(ir =>
                {
                    ir.RelativeItem().Row(sub =>
                    {
                        sub.AutoItem().Text("MICRO").FontSize(8.5f).FontColor("#000000");
                        sub.RelativeItem().PaddingLeft(6).Text($"{headMicro} %").Bold().FontSize(8.5f).FontColor("#000000");
                    });
                    ir.RelativeItem().Row(sub =>
                    {
                        sub.AutoItem().Text("MACRO").FontSize(8.5f).FontColor("#000000");
                        sub.RelativeItem().PaddingLeft(6).Text($"{headMacro} %").Bold().FontSize(8.5f).FontColor("#000000");
                    });
                    ir.RelativeItem().Row(sub =>
                    {
                        sub.AutoItem().Text("DOUBLE").FontSize(8.5f).FontColor("#000000");
                        sub.RelativeItem().PaddingLeft(6).Text($"{headDouble} %").Bold().FontSize(8.5f).FontColor("#000000");
                    });
                    ir.RelativeItem().Row(sub =>
                    {
                        sub.AutoItem().Text("POINTED").FontSize(8.5f).FontColor("#000000");
                        sub.RelativeItem().PaddingLeft(6).Text($"{headPointed} %").Bold().FontSize(8.5f).FontColor("#000000");
                    });
                });
            });

            // Morphology: Middle Piece Sperm
            string midAbsent = GetVal("Mid-Piece: Absent", "01");
            string midSwollen = GetVal("Mid-Piece: Swollen", "00");
            string midBifurcated = GetVal("Mid-Piece: Bifurcated", "01");

            testCol.Item().PaddingTop(2).Row(r =>
            {
                r.ConstantItem(140).Text("MIDDLE PIECE SPERM").Bold().FontSize(8.8f).FontColor("#000000");
                r.RelativeItem().Row(ir =>
                {
                    ir.RelativeItem().Row(sub =>
                    {
                        sub.AutoItem().Text("ABSENT").FontSize(8.5f).FontColor("#000000");
                        sub.RelativeItem().PaddingLeft(6).Text($"{midAbsent} %").Bold().FontSize(8.5f).FontColor("#000000");
                    });
                    ir.RelativeItem().Row(sub =>
                    {
                        sub.AutoItem().Text("SWOLLEN").FontSize(8.5f).FontColor("#000000");
                        sub.RelativeItem().PaddingLeft(6).Text($"{midSwollen} %").Bold().FontSize(8.5f).FontColor("#000000");
                    });
                    ir.RelativeItem().Row(sub =>
                    {
                        sub.AutoItem().Text("BIFURCATED").FontSize(8.5f).FontColor("#000000");
                        sub.RelativeItem().PaddingLeft(6).Text($"{midBifurcated} %").Bold().FontSize(8.5f).FontColor("#000000");
                    });
                    ir.RelativeItem(); // Blank 4th column to keep columns 1, 2, 3 aligned with Head and Tail
                });
            });

            // Morphology: Tail of Sperm
            string tailAbsent = GetVal("Tail: Absent", "00");
            string tailCurled = GetVal("Tail: Curled", "01");
            string tailDouble = GetVal("Tail: Double", "00");
            string tailSmall = GetVal("Tail: Small", "00");

            testCol.Item().PaddingTop(2).Row(r =>
            {
                r.ConstantItem(140).Text("TAIL OF SPERM").Bold().FontSize(8.8f).FontColor("#000000");
                r.RelativeItem().Row(ir =>
                {
                    ir.RelativeItem().Row(sub =>
                    {
                        sub.AutoItem().Text("ABSENT").FontSize(8.5f).FontColor("#000000");
                        sub.RelativeItem().PaddingLeft(6).Text($"{tailAbsent} %").Bold().FontSize(8.5f).FontColor("#000000");
                    });
                    ir.RelativeItem().Row(sub =>
                    {
                        sub.AutoItem().Text("CURLED").FontSize(8.5f).FontColor("#000000");
                        sub.RelativeItem().PaddingLeft(6).Text($"{tailCurled} %").Bold().FontSize(8.5f).FontColor("#000000");
                    });
                    ir.RelativeItem().Row(sub =>
                    {
                        sub.AutoItem().Text("DOUBLE").FontSize(8.5f).FontColor("#000000");
                        sub.RelativeItem().PaddingLeft(6).Text($"{tailDouble} %").Bold().FontSize(8.5f).FontColor("#000000");
                    });
                    ir.RelativeItem().Row(sub =>
                    {
                        sub.AutoItem().Text("SMALL").FontSize(8.5f).FontColor("#000000");
                        sub.RelativeItem().PaddingLeft(6).Text($"{tailSmall} %").Bold().FontSize(8.5f).FontColor("#000000");
                    });
                });
            });

            // Cells: WBC, RBC's, Epithelial, Others
            string wbcVal = GetVal("Pus Cells (WBC)", GetVal("WBC", "2-4"));
            string rbcVal = GetVal("R.B.C's", GetVal("RBC", "NIL"));
            string epithVal = GetVal("Epithelial Cells", GetVal("Epithelial", "NIL"));
            string othersVal = GetVal("Others / Debris", GetVal("Others", "NIL"));

            testCol.Item().PaddingTop(4).Row(r =>
            {
                r.ConstantItem(150).Text("WBC").Bold().FontSize(8.8f).FontColor("#000000");
                r.ConstantItem(50).Text(wbcVal).Bold().FontSize(9.5f).FontColor("#000000");
                r.RelativeItem().Text("/HPF").FontSize(8.5f).FontColor("#000000");
            });

            testCol.Item().PaddingTop(2).Row(r =>
            {
                r.ConstantItem(150).Text("RBC'S").Bold().FontSize(8.8f).FontColor("#000000");
                r.ConstantItem(50).Text(rbcVal).Bold().FontSize(9.5f).FontColor("#000000");
                r.RelativeItem().Text("/HPF").FontSize(8.5f).FontColor("#000000");
            });

            testCol.Item().PaddingTop(2).Row(r =>
            {
                r.ConstantItem(150).Text("EPITHELIAL CELL'S").Bold().FontSize(8.8f).FontColor("#000000");
                r.ConstantItem(50).Text(epithVal).Bold().FontSize(9.5f).FontColor("#000000");
                r.RelativeItem().Text("/HPF").FontSize(8.5f).FontColor("#000000");
            });

            string othersSingle = NormalizeSingleLine(othersVal);
            float othersSize = FitFontSize(othersSingle, 412f, 9.5f, 5.5f, isBold: true);
            testCol.Item().PaddingTop(2).Row(r =>
            {
                r.ConstantItem(150).Text("OTHERS").Bold().FontSize(8.8f).LineHeight(1.0f).FontColor("#000000");
                r.RelativeItem().Text(othersSingle).Bold().FontSize(othersSize).LineHeight(1.0f).FontColor("#000000");
            });

            // 5. CONCLUSION
            string conclusionVal = NormalizeSingleLine(GetVal("Conclusion", ""));
            float concSize = FitFontSize(conclusionVal, 480f, 9.5f, 5.5f, isBold: true);
            testCol.Item().PaddingTop(6).LineHorizontal(0.8f).LineColor("#000000");
            testCol.Item().PaddingVertical(4).Row(r =>
            {
                r.AutoItem().Text("CONCLUSION:").Bold().FontSize(9f).LineHeight(1.0f).FontColor("#000000");
                r.RelativeItem().PaddingLeft(10).Text(conclusionVal).Bold().FontSize(concSize).LineHeight(1.0f).FontColor("#000000");
            });
            testCol.Item().LineHorizontal(0.8f).LineColor("#000000");
        }

        private static (PageSize pageSize, float widthPt, float heightPt) ResolvePageGeometry(string? paperSize, bool useClient85x115)
        {
            string normalized = (paperSize ?? (useClient85x115 ? "8.25x11.5" : "A4")).Trim();
            if (useClient85x115 ||
                normalized.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) ||
                normalized.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase))
            {
                return (new PageSize(594f, 828f), 594f, 828f);
            }
            if (normalized.Equals("Letter", StringComparison.OrdinalIgnoreCase))
            {
                return (PageSizes.Letter, 612f, 792f);
            }
            if (normalized.Equals("Legal", StringComparison.OrdinalIgnoreCase))
            {
                return (PageSizes.Legal, 612f, 1008f);
            }
            return (PageSizes.A4, 595.28f, 841.89f);
        }

        public List<byte[]> RenderDocumentImages(IDocument document, int dpi = 600)
        {
            int clampedDpi = Math.Clamp(dpi, 150, 600);
            var settings = new QuestPDF.Infrastructure.ImageGenerationSettings
            {
                ImageFormat = QuestPDF.Infrastructure.ImageFormat.Png,
                RasterDpi = clampedDpi
            };
            return document.GenerateImages(settings).ToList();
        }

        public string GenerateMultiTestReportPdf(TestOrder order, Patient patient, List<TestTemplate> templates, List<TestResult> allResults, LabSettings lab, string outputPath, bool letterheadOnly = false, bool fullPageZeroMargin = true, bool useClient85x115 = false, string paperSize = "A4")
        {
            var doc = BuildReportDocument(order, patient, templates, allResults, lab, letterheadOnly, fullPageZeroMargin, useClient85x115, paperSize);
            doc.GeneratePdf(outputPath);
            return outputPath;
        }

        private sealed class PreparedReportTest
{
    public required TestTemplate Template { get; init; }
    public required List<TestResult> Results { get; init; }
    public required List<TestResult> TableItems { get; init; }
    public required bool IsHba1c { get; init; }
    public required bool HasDonorDetails { get; init; }
    public required bool IsFullPage { get; init; }        // alone on a page
    public required bool StartsNewPage { get; init; }     // first on a new page, others may follow
    public required string DeptBannerText { get; init; }
}

        private static (bool fits, float perRowAvail) EvaluatePageFit(
            List<PreparedReportTest> pageTests,
            float bodyAvailH,
            float adviceReserveH,
            int maxRowsPerPage)
        {
            int totalRows = 0;
            int deptBanners = 0;
            float fixedBoxesH = 0f;
            string? prevDept = null;

            foreach (var pt in pageTests)
            {
                totalRows += Math.Max(1, pt.TableItems.Count);
                if (prevDept == null || !prevDept.Equals(pt.DeptBannerText, StringComparison.OrdinalIgnoreCase))
                {
                    deptBanners++;
                    prevDept = pt.DeptBannerText;
                }
                if (pt.HasDonorDetails) fixedBoxesH += 88f;
                if (pt.IsHba1c) fixedBoxesH += 292f;
            }

            float deptEstH = (totalRows <= 18 && deptBanners <= 4) ? 17.0f : 14.0f;
            float rowsBudgetH = bodyAvailH - adviceReserveH - fixedBoxesH - (deptBanners * deptEstH);
            float perRowAvail = rowsBudgetH / Math.Max(1, totalRows);

            if (pageTests.Count > 1)
            {
                if (totalRows > maxRowsPerPage) return (false, perRowAvail);
                if (perRowAvail < 9.6f) return (false, perRowAvail);
            }
            else
            {
                if (perRowAvail < 8.5f) return (false, perRowAvail);
            }

            return (true, perRowAvail);
        }

        public Document BuildReportDocument(TestOrder order, Patient patient, List<TestTemplate> templates, List<TestResult> allResults, LabSettings lab, bool letterheadOnly = false, bool fullPageZeroMargin = true, bool useClient85x115 = false, string paperSize = "A4")
        {
            byte[]? bgBytes = fullPageZeroMargin ? GetFullBleedLetterheadBgBytes() : GetLetterheadBgBytes();
            var navyColor = "#0F2C59";
            var textDark = "#111827";
            var tableHeaderBg = "#E8EFF8";
            var dividerColor = "#E2E8F0";

            string fullAddress = FormatCleanAddress(lab);
            string qrData = BuildLabQrData(lab);

            // Ensure parameters, clinical interpretations, and current ParamOrder are loaded from DB
            try
            {
                using var db = new PathoLabDbContext();
                var dbTemplates = db.TestTemplates.Include(t => t.Parameters).ToList();
                foreach (var t in templates)
                {
                    var match = dbTemplates.FirstOrDefault(dt =>
                        (t.Id > 0 && dt.Id == t.Id) ||
                        (!string.IsNullOrWhiteSpace(t.TestCode) && dt.TestCode == t.TestCode) ||
                        (!string.IsNullOrWhiteSpace(t.TestName) && dt.TestName.Equals(t.TestName, StringComparison.OrdinalIgnoreCase)));
                    if (match != null && match.Parameters.Any())
                    {
                        if (t.Parameters == null || !t.Parameters.Any() || t.Parameters.All(p => string.IsNullOrWhiteSpace(p.Interpretation)))
                        {
                            t.Parameters = match.Parameters.OrderBy(p => p.ParamOrder).ThenBy(p => p.Id).ToList();
                        }
                        else
                        {
                            var dbOrdered = match.Parameters.OrderBy(p => p.ParamOrder).ThenBy(p => p.Id).ToList();
                            foreach (var p in t.Parameters)
                            {
                                var dbP = dbOrdered.FirstOrDefault(dp => (p.Id > 0 && dp.Id == p.Id) || dp.ParamName.Equals(p.ParamName, StringComparison.OrdinalIgnoreCase));
                                if (dbP != null) p.ParamOrder = dbP.ParamOrder;
                            }
                            t.Parameters = t.Parameters.OrderBy(p => p.ParamOrder).ThenBy(p => p.Id).ToList();
                        }
                    }
                    else if (t.Parameters != null && t.Parameters.Any())
                    {
                        t.Parameters = t.Parameters.OrderBy(p => p.ParamOrder).ThenBy(p => p.Id).ToList();
                    }
                }
            }
            catch { }

            // Page Geometry Setup (A4, 8.25" x 11.5", Letter, or Legal)
            var (resolvedPageSize, pageW, pageH) = ResolvePageGeometry(paperSize, useClient85x115);
            float marginH = 20f; // Horizontal safety margin prevents left/right text clipping on physical printers
            float marginTop = fullPageZeroMargin ? 166f : 180f;
            float marginBottom = fullPageZeroMargin ? 84f : 96f;
            float printableWidth = pageW - (marginH * 2f);

            // Resolve clinical remarks ahead of layout so vertical expansion calculates accurately
            string? reportRemarks = !string.IsNullOrWhiteSpace(order.Remarks) ? order.Remarks.Trim() : null;
            if (string.IsNullOrWhiteSpace(reportRemarks))
            {
                var lastTemplate = templates.LastOrDefault();
                var lastResWithAdvice = lastTemplate != null
                    ? allResults.FirstOrDefault(r => r.TemplateId == lastTemplate.Id && !string.IsNullOrWhiteSpace(r.ExtraJson))
                    : null;

                var resWithAdvice = lastResWithAdvice ?? allResults.FirstOrDefault(r => !string.IsNullOrWhiteSpace(r.ExtraJson));
                if (resWithAdvice != null)
                {
                    try
                    {
                        using var doc = System.Text.Json.JsonDocument.Parse(resWithAdvice.ExtraJson!);
                        if (doc.RootElement.TryGetProperty("CustomAdvice", out var advProp))
                        {
                            string adv = advProp.GetString() ?? "";
                            if (!string.IsNullOrWhiteSpace(adv)) reportRemarks = adv.Trim();
                        }
                    }
                    catch { }
                }
            }

            // Compact, Clean Spacing Between Test Rows (avoids huge empty gaps between consecutive tests)
            float dynamicRowPadV = fullPageZeroMargin ? 1.8f : 1.1f;
            float dynamicDeptPadV = fullPageZeroMargin ? 2.4f : 2.2f;
            float postTableAdviceTopPad = 6f;
            bool isSinglePageExpandable = false;

            if (fullPageZeroMargin && templates.Count <= 12)
            {
                int estRows = 0;
                int estDepts = 0;
                bool anyFullPage = false;
                bool anyHba1c = false;
                bool anyDonor = false;
                string? prevDept = null;

                foreach (var t in templates)
                {
                    var trs = allResults.Where(r => r.TemplateId == t.Id).ToList();
                    if (!trs.Any())
                    {
                        var pNames = t.Parameters.Select(p => p.ParamName).ToHashSet();
                        trs = allResults.Where(r => pNames.Contains(r.ParamName)).ToList();
                    }
                    int count = trs.Any() ? trs.Count : t.Parameters.Count;
                    if (IsFullPageMultiParamTest(t, count)) anyFullPage = true;
                    if (t.TestName.Contains("HBA1C", StringComparison.OrdinalIgnoreCase) || t.TestCode == "109") anyHba1c = true;
                    if (trs.Any(r => r.ParamName.StartsWith("Donor ", StringComparison.OrdinalIgnoreCase) || r.ParamName.StartsWith("Recipient ", StringComparison.OrdinalIgnoreCase))) anyDonor = true;

                    string dName = FormatDepartmentBanner(t.Department ?? InferDepartment(t));
                    if (prevDept == null || !prevDept.Equals(dName, StringComparison.OrdinalIgnoreCase))
                    {
                        estDepts++;
                        prevDept = dName;
                    }
                    estRows += Math.Max(1, count);
                }

                if (!anyFullPage && estRows <= 18)
                {
                    isSinglePageExpandable = true;
                    // Available vertical space inside page.Content() after Header (~138pt) and safe cushion (18pt)
                    float availContentH = pageH - marginTop - marginBottom - 138f - 18f;
                    float adviceH = !string.IsNullOrWhiteSpace(reportRemarks) ? 52f : 0f;
                    float hba1cH = anyHba1c ? 305f : 0f;
                    float donorH = anyDonor ? 82f : 0f;
                    float baseRowsH = (estRows * 16f) + (estDepts * 19f) + adviceH + hba1cH + donorH;
                    float extraV = Math.Max(0f, availContentH - baseRowsH);

                    if (estRows >= 1 && extraV > 12f)
                    {
                        // Keep test rows crisp and compact (max 3.0pt per side instead of large vertical gaps)
                        float addPerRowSide = Math.Min(1.2f, ((extraV * 0.12f) / estRows) / 2f);
                        dynamicRowPadV = 1.8f + addPerRowSide;
                        dynamicDeptPadV = 2.4f + Math.Min(0.8f, addPerRowSide * 0.5f);

                        float usedByRows = (addPerRowSide * 2f * estRows) + ((dynamicDeptPadV - 2.4f) * 2f * estDepts);
                        float leftover = Math.Max(0f, extraV - usedByRows);
                        if (!string.IsNullOrWhiteSpace(reportRemarks) && leftover > 10f)
                        {
                            postTableAdviceTopPad = 10f + Math.Min(110f, leftover * 0.45f);
                        }
                    }
                }
            }

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(resolvedPageSize);
                    page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(10f).FontColor(textDark));

                    if (!letterheadOnly && bgBytes != null)
                    {
                        if (fullPageZeroMargin)
                            page.Background().Image(bgBytes).FitUnproportionally();
                        else
                            page.Background().Image(bgBytes).FitArea();
                    }

                    page.MarginTop(marginTop);
                    page.MarginBottom(marginBottom);
                    page.MarginHorizontal(marginH);

                    // Header: Patient Information Bar + Department Banner + Universal Column Headers printed on EVERY page
                    page.Header().Column(headerCol =>
                    {
                        // 1. Patient Demographics Bar (3 Columns + QR code)
                        ComposePatientBar(headerCol.Item(), patient, order, qrData, isReceipt: false, lab: lab, printableWidth: printableWidth);

                        // 2. Department Banner (Centered in the middle, dynamic size: large when short, small when long)
                        string reportDept = templates.Count == 1 
                            ? InferDepartment(templates[0]).ToUpper() 
                            : (templates.All(t => InferDepartment(t).Equals(InferDepartment(templates[0]), StringComparison.OrdinalIgnoreCase))
                                ? InferDepartment(templates[0]).ToUpper()
                                : "PATHOLOGY LABORATORY REPORT");

                        headerCol.Item().PaddingTop(2).Column(deptCol =>
                        {
                            string reportDeptLine = NormalizeSingleLine(reportDept);
                            float topDeptSize = FitFontSize(reportDeptLine, printableWidth - 12f, 12.5f, 7.0f, true);
                            deptCol.Item().AlignCenter().Text(reportDeptLine)
                                .FontFamily("Arial").Bold().FontSize(topDeptSize).LineHeight(1.0f).FontColor(navyColor).LetterSpacing(0.06f);
                            deptCol.Item().PaddingTop(1f).PaddingBottom(2.5f).LineHorizontal(0.8f).LineColor(navyColor);
                        });

                        // 3. Universal Column Headers: Rendered EXACTLY ONCE per page at the top of every page!
                        headerCol.Item().Table(headerTable =>
                        {
                            headerTable.ColumnsDefinition(cols =>
                            {
                                cols.RelativeColumn(1.70f); // TEST
                                cols.ConstantColumn(100);   // RESULT (12pt Bold)
                                cols.ConstantColumn(92);    // FLAG
                                cols.ConstantColumn(82);    // UNIT
                                cols.ConstantColumn(105);   // NORMAL VALUE
                            });

                            headerTable.Cell().Background(tableHeaderBg).PaddingVertical(2.2f).PaddingHorizontal(4).Text("TEST").SemiBold().FontSize(9.5f).FontColor(navyColor);
                            headerTable.Cell().Background(tableHeaderBg).PaddingVertical(2.2f).PaddingHorizontal(2).AlignCenter().Text("RESULT").Bold().FontSize(12f).FontColor(navyColor);
                            headerTable.Cell().Background(tableHeaderBg).PaddingVertical(2.2f).PaddingHorizontal(2).AlignCenter().Text("FLAG").SemiBold().FontSize(9.5f).FontColor(navyColor);
                            headerTable.Cell().Background(tableHeaderBg).PaddingVertical(2.2f).PaddingHorizontal(2).AlignCenter().Text("UNIT").SemiBold().FontSize(9.5f).FontColor(navyColor);
                            headerTable.Cell().Background(tableHeaderBg).PaddingVertical(2.2f).PaddingHorizontal(4).Text("NORMAL VALUE").SemiBold().FontSize(9.5f).FontColor(navyColor);
                        });
                    });

                    // Flowing Content
                    page.Content().Column(col =>
                    {
                        const int maxTestsPerPage = 33;
                        const float twoLineAdviceH = 34f; // Reserve space for 2 advice lines at the bottom of every page above the letterhead footer
                        float availPageBodyH = Math.Max(340f, pageH - marginTop - marginBottom - 144f);

                        int adviceLines = 0;
                        if (!string.IsNullOrWhiteSpace(reportRemarks))
                        {
                            string[] paragraphs = reportRemarks.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                            for (int pIdx = 0; pIdx < paragraphs.Length; pIdx++)
                            {
                                int len = paragraphs[pIdx].Trim().Length + (pIdx == 0 ? 32 : 0);
                                adviceLines += Math.Max(1, (int)Math.Ceiling(len / 96.0));
                            }
                        }
                        float adviceEstH = adviceLines > 0
                            ? Math.Max(twoLineAdviceH, 8f + (adviceLines * 13.8f))
                            : 0f;

                        var adminParams = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                        {
                            "Donor Name", "Donor CNIC", "Donor Contact Number", "Donor Blood Group", "Donor Rh Factor",
                            "Recipient Name", "Patient Blood Group", "Patient Rh Factor"
                        };

                        var preparedTests = new List<PreparedReportTest>(templates.Count);
                        foreach (var template in templates)
                        {
                            var templateParams = template.Parameters ?? new List<TestParameter>();
                            var templateResults = allResults.Where(r => r.TemplateId == template.Id).ToList();
                            if (!templateResults.Any())
                            {
                                var paramNames = templateParams.Select(p => p.ParamName).ToHashSet();
                                templateResults = allResults.Where(r => paramNames.Contains(r.ParamName)).ToList();
                            }

                            if (!templateResults.Any())
                            {
                                foreach (var p in templateParams.OrderBy(p => p.ParamOrder).ThenBy(p => p.Id))
                                {
                                    templateResults.Add(new TestResult
                                    {
                                        ParamId = p.Id,
                                        ParamName = p.ParamName,
                                        ResultValue = p.DefaultVal ?? "-",
                                        Unit = p.Unit,
                                        NormalRange = p.NormalRange,
                                        Flag = "-"
                                    });
                                }
                            }
                            else if (templateParams.Any())
                            {
                                var orderedParams = templateParams.OrderBy(p => p.ParamOrder).ThenBy(p => p.Id).ToList();
                                int GetParamSortIndex(TestResult r)
                                {
                                    if (r.ParamId.HasValue && r.ParamId.Value > 0)
                                    {
                                        int byId = orderedParams.FindIndex(p => p.Id == r.ParamId.Value);
                                        if (byId >= 0) return byId;
                                    }
                                    int byName = orderedParams.FindIndex(p => p.ParamName.Equals(r.ParamName, StringComparison.OrdinalIgnoreCase));
                                    return byName >= 0 ? byName : int.MaxValue;
                                }
                                templateResults = templateResults.OrderBy(GetParamSortIndex).ToList();
                            }

                            bool isHba1c = template.TestName.Contains("HBA1C", StringComparison.OrdinalIgnoreCase) ||
                                           template.TestCode == "109";

                            bool hasDonorDetails = templateResults.Any(r =>
                                r.ParamName.StartsWith("Donor ", StringComparison.OrdinalIgnoreCase) ||
                                r.ParamName.StartsWith("Recipient ", StringComparison.OrdinalIgnoreCase));

                            var tableItems = hasDonorDetails
                                ? templateResults.Where(x => !adminParams.Contains(x.ParamName.Trim())).ToList()
                                : templateResults;

                            bool isFullPage = IsFullPageMultiParamTest(template, templateResults.Count);
                            string templateDept = InferDepartment(template).ToUpper();
                            string deptBannerText = NormalizeSingleLine(FormatDepartmentBanner(template.Department ?? templateDept));

                            bool startsNewPage = !isFullPage && StartsNewPageTest(template);

                            preparedTests.Add(new PreparedReportTest
                            {
                                Template = template,
                                Results = templateResults,
                                TableItems = tableItems,
                                IsHba1c = isHba1c,
                                HasDonorDetails = hasDonorDetails,
                                IsFullPage = isFullPage,
                                StartsNewPage = startsNewPage,
                                DeptBannerText = deptBannerText
                            });
                        }

                        // Partition tests across pages: pack up to 33 tests per page while reserving 2-line advice space
                        // and moving any test that would overlap the letterhead footer onto the next page.
                        var plannedPages = new List<(List<PreparedReportTest> Tests, float PerRowAvail)>();
                        var currentPageTests = new List<PreparedReportTest>();

                        for (int i = 0; i < preparedTests.Count; i++)
                        {
                            var item = preparedTests[i];

                            // Rule 1: Fully dedicated page (nothing above, nothing below)
                            if (item.IsFullPage)
                            {
                                if (currentPageTests.Count > 0)
                                {
                                    var (_, prevPerRow) = EvaluatePageFit(currentPageTests, availPageBodyH, twoLineAdviceH, maxTestsPerPage);
                                    plannedPages.Add((currentPageTests, prevPerRow));
                                    currentPageTests = new List<PreparedReportTest>();
                                }

                                var fullList = new List<PreparedReportTest> { item };
                                float fullReserve = (i == preparedTests.Count - 1) ? Math.Max(twoLineAdviceH, adviceEstH) : twoLineAdviceH;
                                var (_, fullPerRow) = EvaluatePageFit(fullList, availPageBodyH, fullReserve, maxTestsPerPage);
                                plannedPages.Add((fullList, fullPerRow));
                                continue;
                            }

                            // Rule 2: First-on-page test (must start a new page, others may follow below it)
                            if (item.StartsNewPage && currentPageTests.Count > 0)
                            {
                                var (_, curPerRow) = EvaluatePageFit(currentPageTests, availPageBodyH, twoLineAdviceH, maxTestsPerPage);
                                plannedPages.Add((currentPageTests, curPerRow));
                                currentPageTests = new List<PreparedReportTest>();
                            }

                            if (currentPageTests.Count > 0)
                            {
                                var candidate = new List<PreparedReportTest>(currentPageTests) { item };
                                float checkReserve = (i == preparedTests.Count - 1) ? Math.Max(twoLineAdviceH, adviceEstH) : twoLineAdviceH;
                                var (fits, _) = EvaluatePageFit(candidate, availPageBodyH, checkReserve, maxTestsPerPage);
                                if (!fits)
                                {
                                    var (_, curPerRow) = EvaluatePageFit(currentPageTests, availPageBodyH, twoLineAdviceH, maxTestsPerPage);
                                    plannedPages.Add((currentPageTests, curPerRow));
                                    currentPageTests = new List<PreparedReportTest>();
                                }
                            }

                            currentPageTests.Add(item);
                        }

                        if (currentPageTests.Count > 0)
                        {
                            float finalReserve = Math.Max(twoLineAdviceH, adviceEstH);
                            var (_, finalPerRow) = EvaluatePageFit(currentPageTests, availPageBodyH, finalReserve, maxTestsPerPage);
                            plannedPages.Add((currentPageTests, finalPerRow));
                        }

                        if (plannedPages.Count > 1)
                        {
                            isSinglePageExpandable = false;
                            dynamicRowPadV = fullPageZeroMargin ? 1.8f : 1.1f;
                            dynamicDeptPadV = fullPageZeroMargin ? 2.4f : 2.2f;
                            postTableAdviceTopPad = 6f;
                        }

                        for (int pageIdx = 0; pageIdx < plannedPages.Count; pageIdx++)
                        {
                            if (pageIdx > 0)
                            {
                                col.Item().PageBreak();
                            }

                            var pagePlan = plannedPages[pageIdx];
                            var pageTests = pagePlan.Tests;
                            float perRowAvail = pagePlan.PerRowAvail;
                            bool isLastPlannedPage = (pageIdx == plannedPages.Count - 1);
                            string? lastDept = null;

                            float testRowPadV = dynamicRowPadV;
                            float testDeptPadV = dynamicDeptPadV;
                            float testNameCap = 11.2f;
                            float testResCap = 12.5f;
                            float testFlagCap = 10.8f;
                            float testUnitCap = 10.8f;
                            float testNormCap = 11.2f;

                            if (perRowAvail < 14.5f)
                            {
                                // Very dense pages/panels (up to 33 tests per page with 2 advice lines)
                                testRowPadV = Math.Clamp((perRowAvail - 9.2f) * 0.25f, 0.3f, 1.0f);
                                testDeptPadV = 1.4f;
                                float lineCap = Math.Clamp(perRowAvail - (testRowPadV * 2f) - 1.3f, 6.8f, 9.6f);
                                testNameCap = lineCap;
                                testResCap = Math.Min(10.2f, lineCap + 0.6f);
                                testFlagCap = lineCap;
                                testUnitCap = lineCap;
                                testNormCap = lineCap;
                                if (isLastPlannedPage) postTableAdviceTopPad = 4f;
                            }
                            else if (perRowAvail < 18.5f)
                            {
                                // Medium-dense pages/panels (e.g. 19-24 rows)
                                testRowPadV = 1.15f;
                                testDeptPadV = 1.8f;
                                testNameCap = 9.8f;
                                testResCap = 11.0f;
                                testFlagCap = 9.6f;
                                testUnitCap = 9.6f;
                                testNormCap = 9.8f;
                                if (isLastPlannedPage) postTableAdviceTopPad = 5f;
                            }
                            else if (isSinglePageExpandable && perRowAvail < 21.5f)
                            {
                                testRowPadV = Math.Min(dynamicRowPadV, Math.Max(1.1f, (perRowAvail - 15.0f) * 0.35f));
                            }

                            for (int tIdx = 0; tIdx < pageTests.Count; tIdx++)
                            {
                                var item = pageTests[tIdx];
                                var template = item.Template;
                                var templateResults = item.Results;
                                var tableItems = item.TableItems;
                                bool isHba1c = item.IsHba1c;
                                bool hasDonorDetails = item.HasDonorDetails;
                                bool isLastTemplate = isLastPlannedPage && (tIdx == pageTests.Count - 1);

                                if (isHba1c && isLastTemplate)
                                {
                                    postTableAdviceTopPad = Math.Min(postTableAdviceTopPad, 10f);
                                }

                                string cleanTestTitle = CleanTestName(template.TestName).ToUpper();

                                var testContainer = col.Item().ShowEntire();
                                testContainer.Column(testCol =>
                                {

                                if (hasDonorDetails)
                                {
                                    string GetVal(string name, string fallback = "-")
                                    {
                                        var item = templateResults.FirstOrDefault(x => x.ParamName.Equals(name, StringComparison.OrdinalIgnoreCase));
                                        return string.IsNullOrWhiteSpace(item?.ResultValue) ? fallback : item.ResultValue.Trim();
                                    }

                                    testCol.Item().PaddingBottom(4).Border(0.8f).BorderColor("#CBD5E1").Background("#F8FAFC").Padding(6).Row(r =>
                                    {
                                        float donorColWidth = Math.Max(220f, ((printableWidth - 12f - 14f) / 2f) - 2f);
                                        // Donor Column
                                        r.RelativeItem().Column(dc =>
                                        {
                                            dc.Item().Text("DONOR INFORMATION").Bold().FontSize(10.5f).LineHeight(1.0f).FontColor(navyColor);
                                            ComposeSingleLineField(dc, "Donor Name: ", 10.5f, GetVal("Donor Name"), 11.0f, donorColWidth, valueBold: true, topPadding: 2f);
                                            ComposeSingleLineField(dc, "Donor CNIC: ", 10.2f, GetVal("Donor CNIC"), 10.8f, donorColWidth, valueBold: false, topPadding: 1f);
                                            ComposeSingleLineField(dc, "Contact No: ", 10.2f, GetVal("Donor Contact Number"), 10.8f, donorColWidth, valueBold: false, topPadding: 1f);
                                            ComposeSingleLineField(dc, "Blood Group: ", 10.2f, $"{GetVal("Donor Blood Group")} (Rh: {GetVal("Donor Rh Factor")})", 10.8f, donorColWidth, valueBold: true, topPadding: 2f);
                                        });

                                        r.ConstantItem(14);

                                        // Recipient Column
                                        r.RelativeItem().Column(rc =>
                                        {
                                            rc.Item().Text("PATIENT / RECIPIENT INFORMATION").Bold().FontSize(10.5f).LineHeight(1.0f).FontColor(navyColor);
                                            ComposeSingleLineField(rc, "Recipient Name: ", 10.5f, GetVal("Recipient Name", patient.Name), 11.0f, donorColWidth, valueBold: true, topPadding: 2f);
                                            ComposeSingleLineField(rc, "Patient CNIC: ", 10.2f, patient.Cnic ?? "-", 10.8f, donorColWidth, valueBold: false, topPadding: 1f);
                                            ComposeSingleLineField(rc, "Blood Group: ", 10.2f, $"{GetVal("Patient Blood Group")} (Rh: {GetVal("Patient Rh Factor")})", 10.8f, donorColWidth, valueBold: true, topPadding: 2f);

                                            string comp = GetVal("Compatibility", "Compatible");
                                            bool isNonComp = comp.Contains("No", StringComparison.OrdinalIgnoreCase) ||
                                                             comp.Contains("Incompat", StringComparison.OrdinalIgnoreCase) ||
                                                             comp.Contains("Not", StringComparison.OrdinalIgnoreCase) ||
                                                             comp.Contains("Non", StringComparison.OrdinalIgnoreCase);
                                            bool isComp = !isNonComp && (comp.Equals("Yes", StringComparison.OrdinalIgnoreCase) || comp.Contains("compat", StringComparison.OrdinalIgnoreCase));
                                            string compText = isNonComp ? "NON COMPATIBLE" : (isComp ? "COMPATIBLE" : comp.ToUpper());
                                            ComposeSingleLineField(rc, "Compatibility: ", 10.2f, compText, 10.8f, donorColWidth, valueBold: true, valueColor: isNonComp ? "#DC2626" : "#16A34A", topPadding: 1f);
                                        });
                                    });
                                }

                                string templateDept = InferDepartment(template).ToUpper();

                                // Parameters Table - Rows only (Headers printed once per page in page.Header)
                                testCol.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(cols =>
                                    {
                                        cols.RelativeColumn(1.70f); // TEST
                                        cols.ConstantColumn(100);   // RESULT (12pt Bold)
                                        cols.ConstantColumn(92);    // FLAG
                                        cols.ConstantColumn(82);    // UNIT
                                        cols.ConstantColumn(105);   // NORMAL VALUE
                                    });

                                    string deptBannerText = NormalizeSingleLine(FormatDepartmentBanner(template.Department ?? templateDept));
                                    bool showDeptHeader = (lastDept == null || !lastDept.Equals(deptBannerText, StringComparison.OrdinalIgnoreCase));
                                    if (showDeptHeader)
                                    {
                                        lastDept = deptBannerText;
                                        // Centered Department Banner row (in the middle, no test names)
                                        float deptBannerSize = FitFontSize(deptBannerText, printableWidth - 12f, 10.8f, 6.0f, true);
                                        table.Cell().ColumnSpan(5).Background("#EEF2F6").BorderTop(0.5f).BorderBottom(0.5f).BorderColor(navyColor).PaddingVertical(testDeptPadV).PaddingHorizontal(6).AlignCenter()
                                            .Text(deptBannerText).Bold().FontSize(deptBannerSize).LineHeight(1.0f).FontColor(navyColor);
                                    }

                                    float testColUsable = Math.Max(120f, printableWidth - 100f - 92f - 82f - 105f - 8f);
                                    foreach (var r in tableItems)
                                    {
                                        string rawParam = string.IsNullOrWhiteSpace(r.ParamName) ? cleanTestTitle : r.ParamName.Trim();
                                        string displayName = NormalizeSingleLine(CleanTestName(rawParam));

                                        var paramObj = template.Parameters.FirstOrDefault(p => p.ParamName == r.ParamName || p.Id == r.ParamId);
                                        bool isCompatParam = (r.ParamName ?? "").IndexOf("compat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                             (r.NormalRange ?? "").IndexOf("compat", StringComparison.OrdinalIgnoreCase) >= 0;

                                        string flag;
                                        if (isCompatParam)
                                        {
                                            flag = ClinicalFlagEvaluator.EvaluateFlag(
                                                r.ParamName,
                                                r.ResultValue,
                                                r.NormalRange,
                                                paramObj?.MinVal ?? 0,
                                                paramObj?.MaxVal ?? 0);
                                        }
                                        else
                                        {
                                            flag = !string.IsNullOrWhiteSpace(r.Flag)
                                                ? r.Flag
                                                : ClinicalFlagEvaluator.EvaluateFlag(
                                                    r.ParamName,
                                                    r.ResultValue,
                                                    r.NormalRange,
                                                    paramObj?.MinVal ?? 0,
                                                    paramObj?.MaxVal ?? 0);
                                        }

                                        bool isAbnormal = flag.Equals("High", StringComparison.OrdinalIgnoreCase) ||
                                                          flag.Equals("Low", StringComparison.OrdinalIgnoreCase) ||
                                                          flag.Equals("Positive", StringComparison.OrdinalIgnoreCase) ||
                                                          flag.Equals("Non Compatible", StringComparison.OrdinalIgnoreCase);

                                        // Dynamic auto-fit for Test / Parameter Name (large when short, small when long, single line)
                                        float nameSize = FitFontSize(displayName, testColUsable, testNameCap, 4.2f, isBold: false);
                                        table.Cell().BorderBottom(0.5f).BorderColor(dividerColor).PaddingVertical(testRowPadV).PaddingHorizontal(3)
                                            .Text(displayName).FontSize(nameSize).LineHeight(1.0f).FontColor("#1F2937");

                                        // Result value: 12.5pt Bold when short, auto-scales down for long values or ultra-dense panels
                                        string resText = NormalizeSingleLine(string.IsNullOrWhiteSpace(r.ResultValue) ? "-" : r.ResultValue);
                                        float resSize = FitFontSize(resText, 96f, testResCap, 4.8f, isBold: true);
                                        var resCell = table.Cell().BorderBottom(0.5f).BorderColor(dividerColor).PaddingVertical(testRowPadV).PaddingHorizontal(2).AlignCenter()
                                            .Text(resText).Bold().FontSize(resSize).LineHeight(1.0f);
                                        if (isAbnormal) resCell.FontColor("#DC2626"); else resCell.FontColor("#000000");

                                        // Flag column (92pt -> 86pt usable)
                                        var flagCell = table.Cell().BorderBottom(0.5f).BorderColor(dividerColor).PaddingVertical(testRowPadV).PaddingHorizontal(2).AlignCenter();
                                        if (flag.Equals("Compatible", StringComparison.OrdinalIgnoreCase))
                                        {
                                            float flagSize = FitFontSize(flag, 86f, testFlagCap, 4.8f, isBold: false);
                                            flagCell.Text(flag).FontSize(flagSize).LineHeight(1.0f).FontColor("#16A34A");
                                        }
                                        else if (isAbnormal)
                                        {
                                            string flagText = flag;
                                            if (flag.Equals("Non Compatible", StringComparison.OrdinalIgnoreCase))
                                            {
                                                flagText = "[Non Compatible]";
                                            }
                                            else if (!flag.StartsWith("["))
                                            {
                                                flagText = $"[{flag.ToUpper()}]";
                                            }
                                            flagText = NormalizeSingleLine(flagText);
                                            float flagSize = FitFontSize(flagText, 86f, testFlagCap, 4.8f, isBold: true);
                                            flagCell.Text(flagText).Bold().FontSize(flagSize).LineHeight(1.0f).FontColor("#DC2626");
                                        }
                                        else if (flag.Equals("Normal", StringComparison.OrdinalIgnoreCase) || flag.Equals("Negative", StringComparison.OrdinalIgnoreCase))
                                        {
                                            float flagSize = FitFontSize(flag, 86f, testFlagCap, 4.8f, isBold: false);
                                            flagCell.Text(flag).FontSize(flagSize).LineHeight(1.0f).FontColor("#16A34A");
                                        }
                                        else
                                        {
                                            string flagText = NormalizeSingleLine(flag == "-" ? "-" : flag);
                                            float flagSize = FitFontSize(flagText, 86f, testFlagCap, 4.8f, isBold: false);
                                            flagCell.Text(flagText).FontSize(flagSize).LineHeight(1.0f).FontColor("#4B5563");
                                        }

                                        // Unit column (82pt -> 76pt usable)
                                        string unitText = NormalizeSingleLine(string.IsNullOrWhiteSpace(r.Unit) ? "-" : r.Unit);
                                        float unitSize = FitFontSize(unitText, 76f, testUnitCap, 4.6f, isBold: false);
                                        table.Cell().BorderBottom(0.5f).BorderColor(dividerColor).PaddingVertical(testRowPadV).PaddingHorizontal(2).AlignCenter()
                                            .Text(unitText).FontSize(unitSize).LineHeight(1.0f).FontColor("#4B5563");

                                        // Normal Reference Value column (105pt -> 97pt usable)
                                        string normText = NormalizeSingleLine(string.IsNullOrWhiteSpace(r.NormalRange) ? "-" : r.NormalRange);
                                        float normSize = FitFontSize(normText, 97f, testNormCap, 4.5f, isBold: false);
                                        table.Cell().BorderBottom(0.5f).BorderColor(dividerColor).PaddingVertical(testRowPadV).PaddingHorizontal(4)
                                            .Text(normText).FontSize(normSize).LineHeight(1.0f).FontColor("#4B5563");
                                    }
                                });

                                // Mandatory HbA1c Explanatory Note & Reference Graph (Rendered ONLY for HbA1c test directly below its parameters table)
                                if (isHba1c)
                                {
                                    float chartMaxW = isLastTemplate && adviceEstH > 45f
                                        ? Math.Clamp(345f - ((adviceEstH - 45f) * 1.1f), 260f, 345f)
                                        : (isSinglePageExpandable ? 350f : 335f);
                                    // 1. Explanatory Note Paragraph in Justify layout
                                    testCol.Item().PaddingTop(isSinglePageExpandable ? 10 : 6).PaddingBottom(isSinglePageExpandable ? 6 : 4).Text(
                                        "A blood sample can be taken at any time of the day and do not require fasting. High blood glucose level can be found in people with diabetes , critical medical conditions, as well as pregnant women with gestational diabetes. Low blood glucose level commonly affects people with diabetes, rarely it can also occur as a result of other underlying conditions."
                                    ).Justify().FontSize(9.5f).LineHeight(1.20f).FontColor("#1F2937");

                                    // 2. Mandatory HbA1c Clinical Reference Graph
                                    byte[]? chartBytes = GetHba1cChartBytes();
                                    if (chartBytes != null && chartBytes.Length > 0)
                                    {
                                        testCol.Item().PaddingTop(2).AlignCenter().MaxWidth(chartMaxW).Image(chartBytes);
                                    }
                                    else
                                    {
                                        string chartPath = GetHba1cChartPath();
                                        if (!string.IsNullOrEmpty(chartPath) && File.Exists(chartPath))
                                        {
                                            testCol.Item().PaddingTop(2).AlignCenter().MaxWidth(chartMaxW).Image(chartPath);
                                        }
                                    }
                                }
                            });
                            }
                        }

                        // Clinical Interpretation / Report Remarks (Fixed 10.5 pt, wraps naturally to next line)
                        if (!string.IsNullOrWhiteSpace(reportRemarks))
                        {
                            col.Item().ShowEntire().PaddingTop(postTableAdviceTopPad).Row(r =>
                            {
                                r.ConstantItem(2.5f).Background(navyColor);
                                r.RelativeItem().PaddingLeft(6).Text(text =>
                                {
                                    text.Span("Advice & Clinical Interpretation: ").Bold().FontSize(10.5f).LineHeight(1.22f).FontColor("#000000");
                                    text.Span(reportRemarks).FontSize(10.5f).LineHeight(1.22f).FontColor("#374151");
                                });
                            });
                        }
                    });
                });
            });
        }

        public string GenerateMultiTestReceiptPdf(TestOrder order, Patient patient, List<TestTemplate> templates, LabSettings lab, string outputPath, bool letterheadOnly = false, bool fullPageZeroMargin = true, bool useClient85x115 = false, string paperSize = "A4")
        {
            var doc = BuildReceiptDocument(order, patient, templates, lab, letterheadOnly, fullPageZeroMargin, useClient85x115, paperSize);
            doc.GeneratePdf(outputPath);
            return outputPath;
        }

        public Document BuildReceiptDocument(TestOrder order, Patient patient, List<TestTemplate> templates, LabSettings lab, bool letterheadOnly = false, bool fullPageZeroMargin = true, bool useClient85x115 = false, string paperSize = "A4")
        {
            var navyColor = "#1E3A8A";
            var textDark = "#1A202C";
            var tableHeaderBg = "#F1F5F9";
            var dividerColor = "#E2E8F0";

            byte[]? bgBytes = fullPageZeroMargin ? GetFullBleedLetterheadBgBytes() : GetLetterheadBgBytes();
            string qrData = BuildLabQrData(lab);

            var (resolvedPageSize, pageW, pageH) = ResolvePageGeometry(paperSize, useClient85x115);
            float marginH = 20f; // Horizontal safety margin prevents left/right text clipping on physical printers
            float marginTop = fullPageZeroMargin ? 166f : 180f;
            float marginBottom = fullPageZeroMargin ? 78f : 92f;
            float printableWidth = pageW - (marginH * 2f);

            float receiptRowPadV = fullPageZeroMargin ? 2.0f : 1.2f;
            float summaryTopPad = 10f;
            if (fullPageZeroMargin && templates.Count <= 16)
            {
                float availContentH = pageH - marginTop - marginBottom - 122f - 18f;
                float baseH = (templates.Count * 17f) + 120f;
                float extraV = Math.Max(0f, availContentH - baseH);
                if (templates.Count >= 1 && extraV > 12f)
                {
                    float addPerSide = Math.Min(1.6f, ((extraV * 0.14f) / templates.Count) / 2f);
                    receiptRowPadV = 2.0f + addPerSide;
                    float usedRows = addPerSide * 2f * templates.Count;
                    float leftover = Math.Max(0f, extraV - usedRows);
                    summaryTopPad = 10f + Math.Min(180f, leftover * 0.65f);
                }
            }

            float relPool = printableWidth - 30f - 72f - 32f - 78f;
            float descColUsable = (relPool * (5.4f / 8.0f)) - 8f;
            float deptColUsable = (relPool * (2.6f / 8.0f)) - 6f;

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(resolvedPageSize);
                    page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(10f).FontColor(textDark));

                    if (!letterheadOnly && bgBytes != null)
                    {
                        if (fullPageZeroMargin)
                            page.Background().Image(bgBytes).FitUnproportionally();
                        else
                            page.Background().Image(bgBytes).FitArea();
                    }

                    page.MarginTop(marginTop);
                    page.MarginBottom(marginBottom);
                    page.MarginHorizontal(marginH);

                    // Header: Universal 3-Column Patient Bar + Receipt Title Banner printed on EVERY page
                    page.Header().Column(headerCol =>
                    {
                        // 1. Patient Demographics Bar (Same balanced 3-column layout with QR code)
                        ComposePatientBar(headerCol.Item(), patient, order, qrData, isReceipt: false, lab: lab, printableWidth: printableWidth);

                        // 2. Receipt Title Banner (Matching Department Banner: 11.5pt Bold Navy)
                        headerCol.Item().PaddingTop(2).Column(deptCol =>
                        {
                            deptCol.Item().AlignCenter().Text("OFFICIAL CASH RECEIPT & TEST INVOICE")
                                .FontFamily("Arial").Bold().FontSize(11.5f).FontColor(navyColor).LetterSpacing(0.06f);
                            deptCol.Item().PaddingTop(1f).PaddingBottom(2.5f).LineHorizontal(0.8f).LineColor(navyColor);
                        });
                    });

                    // Flowing Receipt Content
                    page.Content().Column(col =>
                    {
                        // Itemized Tests Table
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.ConstantColumn(30);   // Sr #
                                cols.RelativeColumn(5.4f); // Description
                                cols.RelativeColumn(2.6f); // Department
                                cols.ConstantColumn(72);   // Rate
                                cols.ConstantColumn(32);   // Qty
                                cols.ConstantColumn(78);   // Total
                            });

                            table.Header(h =>
                            {
                                h.Cell().Background(tableHeaderBg).PaddingVertical(2.2f).PaddingHorizontal(2).AlignCenter().Text("Sr #").Bold().FontSize(9f).FontColor(navyColor);
                                h.Cell().Background(tableHeaderBg).PaddingVertical(2.2f).PaddingHorizontal(3).Text("TEST DESCRIPTION / INVESTIGATION").Bold().FontSize(9f).FontColor(navyColor);
                                h.Cell().Background(tableHeaderBg).PaddingVertical(2.2f).PaddingHorizontal(2).Text("DEPARTMENT").Bold().FontSize(9f).FontColor(navyColor);
                                h.Cell().Background(tableHeaderBg).PaddingVertical(2.2f).PaddingHorizontal(2).AlignRight().Text("RATE (PKR)").Bold().FontSize(9f).FontColor(navyColor);
                                h.Cell().Background(tableHeaderBg).PaddingVertical(2.2f).PaddingHorizontal(2).AlignCenter().Text("QTY").Bold().FontSize(9f).FontColor(navyColor);
                                h.Cell().Background(tableHeaderBg).PaddingVertical(2.2f).PaddingHorizontal(2).AlignRight().Text("TOTAL (PKR)").Bold().FontSize(9f).FontColor(navyColor);
                            });

                            int sr = 1;
                            foreach (var template in templates)
                            {
                                string cleanName = NormalizeSingleLine(CleanTestName(template.TestName).ToUpper());
                                string deptName = NormalizeSingleLine(InferDepartment(template).ToUpper());

                                table.Cell().BorderBottom(0.5f).BorderColor(dividerColor).PaddingVertical(receiptRowPadV).PaddingHorizontal(2).AlignCenter()
                                    .Text(sr++.ToString()).FontSize(9.5f).LineHeight(1.0f).FontColor("#1F2937");

                                // Description column (large when short, small when long, single line)
                                float descSize = FitFontSize(cleanName, descColUsable, 11.0f, 4.5f, isBold: true);
                                table.Cell().BorderBottom(0.5f).BorderColor(dividerColor).PaddingVertical(receiptRowPadV).PaddingHorizontal(3)
                                    .Text(cleanName).Bold().FontSize(descSize).LineHeight(1.0f).FontColor("#1F2937");

                                // Department column
                                float deptSize = FitFontSize(deptName, deptColUsable, 10.5f, 4.5f, isBold: false);
                                table.Cell().BorderBottom(0.5f).BorderColor(dividerColor).PaddingVertical(receiptRowPadV).PaddingHorizontal(2)
                                    .Text(deptName).FontSize(deptSize).LineHeight(1.0f).FontColor("#4B5563");

                                string rateStr = $"{template.Price:N0}";
                                float rateSize = FitFontSize(rateStr, 66f, 10.5f, 5.0f, isBold: false);
                                table.Cell().BorderBottom(0.5f).BorderColor(dividerColor).PaddingVertical(receiptRowPadV).PaddingHorizontal(2).AlignRight()
                                    .Text(rateStr).FontSize(rateSize).LineHeight(1.0f).FontColor("#4B5563");

                                table.Cell().BorderBottom(0.5f).BorderColor(dividerColor).PaddingVertical(receiptRowPadV).PaddingHorizontal(2).AlignCenter()
                                    .Text("1").FontSize(10.5f).LineHeight(1.0f).FontColor("#4B5563");

                                string totalStr = $"{template.Price:N0}";
                                float totalSize = FitFontSize(totalStr, 72f, 11.2f, 5.0f, isBold: true);
                                table.Cell().BorderBottom(0.5f).BorderColor(dividerColor).PaddingVertical(receiptRowPadV).PaddingHorizontal(2).AlignRight()
                                    .Text(totalStr).Bold().FontSize(totalSize).LineHeight(1.0f).FontColor("#000000");
                            }
                        });

                        // Financial Summary Section (Always stays together with ShowEntire)
                        col.Item().ShowEntire().PaddingTop(summaryTopPad).Row(r =>
                        {
                            // Left Note / Status Box (~275pt inner width)
                            r.RelativeItem(5.2f).Border(0.8f).BorderColor("#CBD5E1").Background("#F8FAFC").Padding(6).Column(status =>
                            {
                                bool isPaid = order.BalanceDue <= 0;
                                var badgeText = isPaid ? "PAYMENT STATUS: PAID IN FULL" : "PAYMENT STATUS: BALANCE DUE";
                                var badgeColor = isPaid ? "#16A34A" : "#DC2626";

                                float sumBoxW = Math.Max(210f, (printableWidth * 0.52f) - 18f);
                                status.Item().Text(badgeText).Bold().FontSize(11.0f).LineHeight(1.0f).FontColor(badgeColor);
                                status.Item().PaddingTop(3).Text($"Payment Mode: Cash").FontSize(9.8f).LineHeight(1.0f).FontColor("#1F2937");

                                string samplingLine = NormalizeSingleLine($"Booking / Sampling Date: {FormatConsistentDate(order.SamplingDate)}");
                                float sampSize = FitFontSize(samplingLine, sumBoxW, 10.0f, 5.0f, isBold: false);
                                status.Item().PaddingTop(1.5f).Text(samplingLine).FontSize(sampSize).LineHeight(1.0f).FontColor("#1F2937");

                                string bringLine = "Please bring this original receipt to collect laboratory reports.";
                                float bringSize = FitFontSize(bringLine, sumBoxW, 9.2f, 5.0f, isBold: false);
                                status.Item().PaddingTop(3).Text(bringLine)
                                    .Italic().FontSize(bringSize).LineHeight(1.0f).FontColor("#64748B");

                                string opLine = NormalizeSingleLine($"Cashier / Operator: {order.CreatedBy ?? "Reception Desk"}  |  Printed: {DateTime.Now:dd/MM/yyyy hh:mm tt}");
                                float opSize = FitFontSize(opLine, sumBoxW, 9.2f, 4.5f, isBold: false);
                                status.Item().PaddingTop(2).Text(opLine)
                                    .FontSize(opSize).LineHeight(1.0f).FontColor("#64748B");
                            });

                            r.ConstantItem(12);

                            // Right Financial Table
                            float finCellW = Math.Max(95f, ((printableWidth * 0.48f) - 24f) / 2f);
                            r.RelativeItem(4.8f).Border(0.8f).BorderColor("#CBD5E1").Background("#F8FAFC").Padding(6).Table(t =>
                            {
                                t.ColumnsDefinition(cols =>
                                {
                                    cols.RelativeColumn();
                                    cols.RelativeColumn();
                                });

                                void AddFinRow(string label, string val, bool bold = false, string? valColor = null, float fontSize = 10.5f)
                                {
                                    string cleanLbl = NormalizeSingleLine(label);
                                    string cleanV = NormalizeSingleLine(val);
                                    float lblSz = FitFontSize(cleanLbl, finCellW, fontSize, 5.5f, bold);
                                    float vSz = FitFontSize(cleanV, finCellW, fontSize, 5.5f, bold);
                                    var cellL = t.Cell().Padding(1.5f).Text(cleanLbl).FontSize(lblSz).LineHeight(1.0f);
                                    if (bold) cellL.Bold();
                                    var cellV = t.Cell().Padding(1.5f).AlignRight().Text(cleanV).FontSize(vSz).LineHeight(1.0f).FontColor(valColor ?? "#000000");
                                    if (bold) cellV.Bold();
                                }

                                AddFinRow("Subtotal:", $"PKR {order.Subtotal:N0}", fontSize: 10f);
                                AddFinRow("Discount / Concession:", $"PKR {order.Discount:N0}", fontSize: 10f);
                                AddFinRow("Net Total Payable:", $"PKR {order.NetTotal:N0}", true, "#000000", fontSize: 11f);
                                AddFinRow("Amount Received:", $"PKR {order.PaidAmount:N0}", true, "#16A34A", fontSize: 11f);
                                AddFinRow("Balance Due:", $"PKR {order.BalanceDue:N0}", true, order.BalanceDue > 0 ? "#DC2626" : "#16A34A", fontSize: 12f);
                            });
                        });
                    });
                });
            });
        }

        /// <summary>
        /// Generates a clean printable PDF rate list / catalog of all active tests grouped department-wise with fee only.
        /// </summary>
        public string GenerateTestCatalogPdf(string outputPath)
        {
            using var db = new PathoLabDbContext();
            var lab = db.LabSettings.FirstOrDefault() ?? new LabSettings();
            var templates = db.TestTemplates
                .AsEnumerable()
                .OrderBy(t => int.TryParse(t.TestCode, out int c) ? c : 9999)
                .ThenBy(t => t.TestName)
                .ToList();

            var deptGroups = templates
                .GroupBy(t => string.IsNullOrWhiteSpace(t.Department) ? "OTHER INVESTIGATIONS" : t.Department.Trim().ToUpper())
                .OrderBy(g => g.Key)
                .ToList();

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(20);
                    page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(8.5f));

                    page.Header().Column(c =>
                    {
                        c.Item().Row(r =>
                        {
                            r.RelativeItem().Column(tc =>
                            {
                                tc.Item().Text(lab.LabName ?? "Pasha Lab").Bold().FontSize(16).FontColor("#000000");
                                string addr = FormatCleanAddress(lab);
                                string phone = lab.Phone ?? "0322-7821322";
                                tc.Item().Text($"{addr} • 📞 {phone}").FontSize(8.5f).FontColor("#4A5568");
                            });
                            r.ConstantItem(150).AlignRight().Column(rc =>
                            {
                                rc.Item().Text("OFFICIAL RATE LIST").Bold().FontSize(11).FontColor("#000000");
                                rc.Item().Text($"Total Tests: {templates.Count}").FontSize(8.5f).FontColor("#718096");
                            });
                        });
                        c.Item().PaddingTop(4).LineHorizontal(1.5f).LineColor("#000000");
                    });

                    page.Content().PaddingTop(6).Column(col =>
                    {
                        foreach (var dept in deptGroups)
                        {
                            var testList = dept
                                .OrderBy(t => CleanTestName(t.TestName))
                                .ToList();

                            if (testList.Count == 0) continue;

                            // Department Header Banner
                            col.Item().PaddingTop(6).PaddingBottom(2).Background("#2D3748").PaddingVertical(3).PaddingHorizontal(6).Row(dr =>
                            {
                                dr.RelativeItem().Text(dept.Key).Bold().FontSize(9f).FontColor("#FFFFFF").LetterSpacing(0.06f);
                                dr.ConstantItem(80).AlignRight().Text($"{testList.Count} Tests").FontSize(7.5f).FontColor("#E2E8F0");
                            });

                            // 2-Column Table for this Department
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(cols =>
                                {
                                    cols.RelativeColumn(3.2f); // Left: Test Name
                                    cols.RelativeColumn(1.0f); // Left: Rate (Rs.)
                                    cols.ConstantColumn(16);   // Spacer divider
                                    cols.RelativeColumn(3.2f); // Right: Test Name
                                    cols.RelativeColumn(1.0f); // Right: Rate (Rs.)
                                });

                                table.Header(h =>
                                {
                                    h.Cell().Background("#EDF2F7").BorderBottom(0.5f).BorderColor("#CBD5E1").PaddingVertical(2).PaddingHorizontal(4)
                                        .Text("Test Name").Bold().FontSize(7.8f).FontColor("#1A202C");
                                    h.Cell().Background("#EDF2F7").BorderBottom(0.5f).BorderColor("#CBD5E1").PaddingVertical(2).PaddingHorizontal(4)
                                        .AlignRight().Text("Rate (Rs.)").Bold().FontSize(7.8f).FontColor("#1A202C");

                                    h.Cell().Background("#FFFFFF"); // spacer

                                    h.Cell().Background("#EDF2F7").BorderBottom(0.5f).BorderColor("#CBD5E1").PaddingVertical(2).PaddingHorizontal(4)
                                        .Text("Test Name").Bold().FontSize(7.8f).FontColor("#1A202C");
                                    h.Cell().Background("#EDF2F7").BorderBottom(0.5f).BorderColor("#CBD5E1").PaddingVertical(2).PaddingHorizontal(4)
                                        .AlignRight().Text("Rate (Rs.)").Bold().FontSize(7.8f).FontColor("#1A202C");
                                });

                                int half = (testList.Count + 1) / 2;

                                for (int i = 0; i < half; i++)
                                {
                                    var left = testList[i];
                                    var right = (i + half < testList.Count) ? testList[i + half] : null;

                                    string bg = (i % 2 == 1) ? "#F8FAFC" : "#FFFFFF";

                                    // Left column
                                    table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").PaddingVertical(2f).PaddingHorizontal(4)
                                        .Text(CleanTestName(left.TestName)).FontSize(8f).FontColor("#000000");
                                    table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").PaddingVertical(2f).PaddingHorizontal(4)
                                        .AlignRight().Text($"{left.Price:N0}").Bold().FontSize(8f).FontColor("#000000");

                                    // Spacer
                                    table.Cell().Background("#FFFFFF").BorderRight(1f).BorderColor("#E2E8F0");

                                    // Right column
                                    if (right != null)
                                    {
                                        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").PaddingVertical(2f).PaddingHorizontal(4)
                                            .Text(CleanTestName(right.TestName)).FontSize(8f).FontColor("#000000");
                                        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").PaddingVertical(2f).PaddingHorizontal(4)
                                            .AlignRight().Text($"{right.Price:N0}").Bold().FontSize(8f).FontColor("#000000");
                                    }
                                    else
                                    {
                                        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0");
                                        table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0");
                                    }
                                }
                            });
                        }
                    });

                    page.Footer().Row(r =>
                    {
                        r.RelativeItem().Text($"{lab.LabName ?? "Pasha Lab"} • Official Rate List • Generated {DateTime.Now:dd-MMM-yyyy}").FontSize(7.5f).FontColor("#718096");
                        r.RelativeItem().AlignRight().Text(x =>
                        {
                            x.Span("Page ");
                            x.CurrentPageNumber();
                            x.Span(" of ");
                            x.TotalPages();
                        });
                    });
                });
            }).GeneratePdf(outputPath);

            return outputPath;
        }
    }
}
