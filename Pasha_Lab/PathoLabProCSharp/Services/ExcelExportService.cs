using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Models;

namespace PathoLabProCSharp.Services
{
    public class ExcelExportService
    {
        public string ExportPatientDataToExcel(string filterType = "all", string? selectedDate = null, string? startDate = null, string? endDate = null, string outputPath = "patient_reports_export.xlsx")
        {
            using var db = new PathoLabDbContext();

            var query = db.TestOrders
                .Include(o => o.Patient)
                .Include(o => o.Results)
                .AsQueryable();

            DateTime localToday = DateTime.Today;

            if (filterType.Equals("day", StringComparison.OrdinalIgnoreCase))
            {
                DateTime targetDate = string.IsNullOrWhiteSpace(selectedDate) ? localToday : DateTime.Parse(selectedDate).Date;
                DateTime startUtc = targetDate.ToUniversalTime();
                DateTime endUtc = targetDate.AddDays(1).ToUniversalTime();
                query = query.Where(o => o.CreatedAt >= startUtc && o.CreatedAt < endUtc);
            }
            else if (filterType.Equals("month", StringComparison.OrdinalIgnoreCase))
            {
                DateTime parsedMonth = string.IsNullOrWhiteSpace(selectedDate) ? localToday : DateTime.Parse(selectedDate + "-01").Date;
                DateTime startOfMonth = new DateTime(parsedMonth.Year, parsedMonth.Month, 1);
                DateTime startUtc = startOfMonth.ToUniversalTime();
                DateTime endUtc = startOfMonth.AddMonths(1).ToUniversalTime();
                query = query.Where(o => o.CreatedAt >= startUtc && o.CreatedAt < endUtc);
            }
            else if (filterType.Equals("year", StringComparison.OrdinalIgnoreCase))
            {
                int year = string.IsNullOrWhiteSpace(selectedDate) ? localToday.Year : int.Parse(selectedDate);
                DateTime startOfYear = new DateTime(year, 1, 1);
                DateTime startUtc = startOfYear.ToUniversalTime();
                DateTime endUtc = startOfYear.AddYears(1).ToUniversalTime();
                query = query.Where(o => o.CreatedAt >= startUtc && o.CreatedAt < endUtc);
            }
            else if (filterType.Equals("custom", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(startDate) && !string.IsNullOrWhiteSpace(endDate))
            {
                DateTime sDate = DateTime.Parse(startDate).Date;
                DateTime eDate = DateTime.Parse(endDate).Date.AddDays(1);
                DateTime startUtc = sDate.ToUniversalTime();
                DateTime endUtc = eDate.ToUniversalTime();
                query = query.Where(o => o.CreatedAt >= startUtc && o.CreatedAt < endUtc);
            }

            var orders = query.OrderByDescending(o => o.Id).ToList();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Patient Test Records");

            // Header row
            string[] headers = new string[]
            {
                "Patient ID", "Full Name", "CNIC", "Phone Number", "Age", "Gender",
                "Order No", "Sampling Date", "Report Date", "Tests Ordered", "Referred By", "Status",
                "Subtotal (PKR)", "Discount (PKR)", "Net Total (PKR)", "Paid Amount (PKR)", "Balance Due (PKR)", "Booking Date / Time"
            };

            for (int col = 0; col < headers.Length; col++)
            {
                var cell = worksheet.Cell(1, col + 1);
                cell.Value = headers[col];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            int rowIdx = 2;
            foreach (var order in orders)
            {
                var patient = order.Patient;
                var testNames = order.Results
                    .Select(r => PdfReportService.CleanTestName(r.ParamName))
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Distinct()
                    .ToList();
                string testsSummary = testNames.Count > 0 ? string.Join(", ", testNames) : "-";

                worksheet.Cell(rowIdx, 1).Value = patient?.PatientNo ?? "-";
                worksheet.Cell(rowIdx, 2).Value = patient?.Name ?? "-";
                worksheet.Cell(rowIdx, 3).Value = patient?.Cnic ?? "-";
                worksheet.Cell(rowIdx, 4).Value = patient?.Phone ?? "-";
                worksheet.Cell(rowIdx, 5).Value = patient?.Age ?? "-";
                worksheet.Cell(rowIdx, 6).Value = patient?.Gender ?? "-";

                worksheet.Cell(rowIdx, 7).Value = order.OrderNo;
                worksheet.Cell(rowIdx, 8).Value = order.SamplingDate ?? "-";
                worksheet.Cell(rowIdx, 9).Value = order.ReportDate ?? "-";
                worksheet.Cell(rowIdx, 10).Value = testsSummary;
                worksheet.Cell(rowIdx, 11).Value = order.ReferredBy ?? "-";
                worksheet.Cell(rowIdx, 12).Value = order.Status ?? "Completed";

                worksheet.Cell(rowIdx, 13).Value = order.Subtotal;
                worksheet.Cell(rowIdx, 14).Value = order.Discount;
                worksheet.Cell(rowIdx, 15).Value = order.NetTotal;
                worksheet.Cell(rowIdx, 16).Value = order.PaidAmount;
                worksheet.Cell(rowIdx, 17).Value = order.BalanceDue;
                worksheet.Cell(rowIdx, 18).Value = order.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");

                rowIdx++;
            }

            worksheet.Columns().AdjustToContents();
            workbook.SaveAs(outputPath);

            return outputPath;
        }

        /// <summary>
        /// Exports the official test catalog / rate list with reference ranges, units, and department categorization to an Excel workbook (.xlsx).
        /// </summary>
        public string ExportRateListToExcel(string outputPath)
        {
            using var db = new PathoLabDbContext();
            var lab = db.LabSettings.FirstOrDefault() ?? new LabSettings();

            List<TestTemplate> templates;
            try
            {
                templates = db.TestTemplates
                    .Include(t => t.Parameters)
                    .OrderBy(t => t.Department)
                    .ThenBy(t => t.TestName)
                    .ToList();

                if (templates.Count == 0)
                {
                    templates = DbInitializer.GetClientTemplates();
                }
            }
            catch
            {
                templates = DbInitializer.GetClientTemplates();
            }

            using var workbook = new XLWorkbook();

            workbook.Properties.Title = $"{lab.LabName ?? "Pasha Lab"} - Official Rate List & Reference Values";
            workbook.Properties.Subject = "Laboratory Test Catalog with Biological Reference Intervals and Units";
            workbook.Properties.Author = lab.LabName ?? "Pasha Lab";
            workbook.Properties.Company = lab.PoweredBy ?? "Pasha Medical Centre";

            var navyDark = XLColor.FromHtml("#0F2942");
            var navyAccent = XLColor.FromHtml("#1E3A8A");
            var deptHeaderBg = XLColor.FromHtml("#1E293B");
            var tableHeaderBg = XLColor.FromHtml("#0F172A");
            var subParamBg = XLColor.FromHtml("#F8FAFC");
            var zebraBg = XLColor.FromHtml("#F1F5F9");
            var borderColor = XLColor.FromHtml("#CBD5E1");
            var textMuted = XLColor.FromHtml("#64748B");

            // =========================================================
            // SHEET 1: Master Rate & Reference List
            // =========================================================
            var ws1 = workbook.Worksheets.Add("Official Rate & Reference List");
            ws1.ShowGridLines = true;

            ws1.Range("A1:G1").Merge().Value = (lab.LabName ?? "PASHA LAB & PASHA MEDICAL CENTRE").ToUpper();
            ws1.Range("A1:G1").Style.Font.Bold = true;
            ws1.Range("A1:G1").Style.Font.FontSize = 16;
            ws1.Range("A1:G1").Style.Font.FontColor = navyDark;
            ws1.Range("A1:G1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            ws1.Range("A2:G2").Merge().Value = "OFFICIAL RATE LIST & BIOLOGICAL REFERENCE VALUES DIRECTORY";
            ws1.Range("A2:G2").Style.Font.Bold = true;
            ws1.Range("A2:G2").Style.Font.FontSize = 11;
            ws1.Range("A2:G2").Style.Font.FontColor = navyAccent;
            ws1.Range("A2:G2").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            string addr = lab.Address ?? "Degree College Road, Near Ali Hospital, Chiniot";
            string phone = lab.Phone ?? "0322-7821322";
            string consultant = lab.ConsultantName ?? "Dr. Najaf Ali Pasha (M.B.B.S, FCPS)";
            ws1.Range("A3:G3").Merge().Value = $"📍 {addr}  |  📞 {phone}  |  Consultant: {consultant}";
            ws1.Range("A3:G3").Style.Font.Italic = true;
            ws1.Range("A3:G3").Style.Font.FontSize = 9.5;
            ws1.Range("A3:G3").Style.Font.FontColor = textMuted;
            ws1.Range("A3:G3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            ws1.Range("A4:G4").Merge().Value = $"Total Tests: {templates.Count} Tests Across 9 Diagnostic Sections  |  Currency: Pakistani Rupee (PKR)  |  Generated: {DateTime.Now:dd-MMM-yyyy}";
            ws1.Range("A4:G4").Style.Font.FontSize = 9;
            ws1.Range("A4:G4").Style.Font.FontColor = textMuted;
            ws1.Range("A4:G4").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            string[] headers1 = new[]
            {
                "Sr #",
                "Test Code",
                "Test Name / Investigation",
                "Unit",
                "Normal Reference Value / Interval",
                "Rate (PKR)",
                "Department"
            };

            int row = 6;
            for (int c = 0; c < headers1.Length; c++)
            {
                var cell = ws1.Cell(row, c + 1);
                cell.Value = headers1[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontSize = 10;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = tableHeaderBg;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = borderColor;

                if (c == 0 || c == 1 || c == 3)
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                else if (c == 5)
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                else
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            }
            ws1.Row(row).Height = 26;

            string[] deptOrder = new[]
            {
                "CLINICAL BIOCHEMISTRY",
                "CLINICAL PATHOLOGY",
                "ENDOCRINOLOGY",
                "HAEMATOLOGY",
                "IMMUNOLOGY",
                "MICROBIOLOGY",
                "SEROLOGY",
                "SPECIAL CHEMISTRY",
                "TUMOR MARKERS"
            };

            var deptGroups = templates
                .GroupBy(t => string.IsNullOrWhiteSpace(t.Department) ? "OTHER" : t.Department.Trim().ToUpper())
                .OrderBy(g =>
                {
                    int idx = Array.IndexOf(deptOrder, g.Key);
                    return idx >= 0 ? idx : 999;
                });

            int globalSr = 1;

            foreach (var g in deptGroups)
            {
                row++;
                var deptBanner = ws1.Range(row, 1, row, 7);
                deptBanner.Merge();
                deptBanner.Value = $"❖  {g.Key}  ({g.Count()} Tests)";
                deptBanner.Style.Font.Bold = true;
                deptBanner.Style.Font.FontSize = 10.5;
                deptBanner.Style.Font.FontColor = XLColor.White;
                deptBanner.Style.Fill.BackgroundColor = deptHeaderBg;
                deptBanner.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                deptBanner.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                deptBanner.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                deptBanner.Style.Border.OutsideBorderColor = borderColor;
                ws1.Row(row).Height = 22;

                var deptTests = g.OrderBy(t => PdfReportService.CleanTestName(t.TestName)).ToList();

                for (int tIdx = 0; tIdx < deptTests.Count; tIdx++)
                {
                    row++;
                    var test = deptTests[tIdx];
                    string cleanName = PdfReportService.CleanTestName(test.TestName);
                    bool isZebra = (tIdx % 2 == 1);
                    var rowBg = isZebra ? zebraBg : XLColor.White;

                    bool isMulti = test.Parameters.Count > 1;

                    ws1.Cell(row, 1).Value = globalSr++;
                    ws1.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    ws1.Cell(row, 2).Value = test.TestCode;
                    ws1.Cell(row, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    ws1.Cell(row, 3).Value = cleanName;
                    if (isMulti)
                    {
                        ws1.Cell(row, 3).Style.Font.Bold = true;
                        ws1.Cell(row, 4).Value = "[Panel]";
                        ws1.Cell(row, 4).Style.Font.Italic = true;
                        ws1.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        ws1.Cell(row, 5).Value = $"{test.Parameters.Count} parameters (detailed below)";
                        ws1.Cell(row, 5).Style.Font.Italic = true;
                        ws1.Cell(row, 5).Style.Font.FontColor = textMuted;
                    }
                    else
                    {
                        var singleP = test.Parameters.FirstOrDefault();
                        string unitStr = singleP?.Unit ?? "-";
                        string rangeStr = singleP?.NormalRange ?? "-";

                        ws1.Cell(row, 4).Value = string.IsNullOrWhiteSpace(unitStr) ? "-" : unitStr;
                        ws1.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        ws1.Cell(row, 5).Value = string.IsNullOrWhiteSpace(rangeStr) ? "-" : rangeStr;
                        ws1.Cell(row, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                    }

                    ws1.Cell(row, 6).Value = test.Price;
                    ws1.Cell(row, 6).Style.NumberFormat.Format = "#,##0";
                    ws1.Cell(row, 6).Style.Font.Bold = true;
                    ws1.Cell(row, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                    ws1.Cell(row, 7).Value = g.Key;
                    ws1.Cell(row, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

                    for (int c = 1; c <= 7; c++)
                    {
                        var cell = ws1.Cell(row, c);
                        cell.Style.Fill.BackgroundColor = isMulti ? XLColor.FromHtml("#F8FAFC") : rowBg;
                        cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.OutsideBorderColor = borderColor;
                        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    }
                    ws1.Row(row).Height = 20;

                    if (isMulti)
                    {
                        foreach (var param in test.Parameters)
                        {
                            row++;
                            ws1.Cell(row, 1).Value = "";
                            ws1.Cell(row, 2).Value = param.ParamCode;
                            ws1.Cell(row, 2).Style.Font.FontSize = 8.5;
                            ws1.Cell(row, 2).Style.Font.FontColor = textMuted;
                            ws1.Cell(row, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                            ws1.Cell(row, 3).Value = $"    ↳  {param.ParamName}";
                            ws1.Cell(row, 3).Style.Font.FontSize = 9;

                            string pUnit = string.IsNullOrWhiteSpace(param.Unit) ? "-" : param.Unit;
                            ws1.Cell(row, 4).Value = pUnit;
                            ws1.Cell(row, 4).Style.Font.FontSize = 9;
                            ws1.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                            string pRange = string.IsNullOrWhiteSpace(param.NormalRange) ? "-" : param.NormalRange;
                            ws1.Cell(row, 5).Value = pRange;
                            ws1.Cell(row, 5).Style.Font.FontSize = 9;
                            ws1.Cell(row, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

                            ws1.Cell(row, 6).Value = "-";
                            ws1.Cell(row, 6).Style.Font.FontSize = 9;
                            ws1.Cell(row, 6).Style.Font.FontColor = textMuted;
                            ws1.Cell(row, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                            ws1.Cell(row, 7).Value = g.Key;
                            ws1.Cell(row, 7).Style.Font.FontSize = 8.5;
                            ws1.Cell(row, 7).Style.Font.FontColor = textMuted;
                            ws1.Cell(row, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

                            for (int c = 1; c <= 7; c++)
                            {
                                var cell = ws1.Cell(row, c);
                                cell.Style.Fill.BackgroundColor = subParamBg;
                                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                                cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#E2E8F0");
                                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                            }
                            ws1.Row(row).Height = 18;
                        }
                    }
                }
            }

            ws1.Column(1).Width = 8;
            ws1.Column(2).Width = 14;
            ws1.Column(3).Width = 42;
            ws1.Column(4).Width = 18;
            ws1.Column(5).Width = 46;
            ws1.Column(6).Width = 16;
            ws1.Column(7).Width = 26;
            ws1.SheetView.FreezeRows(6);

            // =========================================================
            // SHEET 2: Master Flat Parameter Directory (Filterable Table)
            // =========================================================
            var ws2 = workbook.Worksheets.Add("All Parameters Directory");
            ws2.ShowGridLines = true;

            string[] headers2 = new[]
            {
                "Sr #",
                "Department",
                "Test Code",
                "Test Name",
                "Parameter Code",
                "Parameter Name",
                "Unit",
                "Normal Reference Range",
                "Test Rate (PKR)",
                "Clinical Notes / Instructions"
            };

            int row2 = 1;
            for (int c = 0; c < headers2.Length; c++)
            {
                var cell = ws2.Cell(row2, c + 1);
                cell.Value = headers2[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontSize = 10;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = tableHeaderBg;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = borderColor;

                if (c == 0 || c == 2 || c == 4 || c == 6)
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                else if (c == 8)
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                else
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            }
            ws2.Row(row2).Height = 26;

            int pSr = 1;
            foreach (var g in deptGroups)
            {
                var deptTests = g.OrderBy(t => PdfReportService.CleanTestName(t.TestName)).ToList();
                foreach (var test in deptTests)
                {
                    string cleanName = PdfReportService.CleanTestName(test.TestName);
                    foreach (var p in test.Parameters)
                    {
                        row2++;
                        bool isZebra = (pSr % 2 == 0);
                        var bg = isZebra ? zebraBg : XLColor.White;

                        ws2.Cell(row2, 1).Value = pSr++;
                        ws2.Cell(row2, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        ws2.Cell(row2, 2).Value = g.Key;
                        ws2.Cell(row2, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

                        ws2.Cell(row2, 3).Value = test.TestCode;
                        ws2.Cell(row2, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        ws2.Cell(row2, 4).Value = cleanName;
                        ws2.Cell(row2, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

                        ws2.Cell(row2, 5).Value = p.ParamCode;
                        ws2.Cell(row2, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        ws2.Cell(row2, 6).Value = p.ParamName;
                        ws2.Cell(row2, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

                        string u = string.IsNullOrWhiteSpace(p.Unit) ? "-" : p.Unit;
                        ws2.Cell(row2, 7).Value = u;
                        ws2.Cell(row2, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        string r = string.IsNullOrWhiteSpace(p.NormalRange) ? "-" : p.NormalRange;
                        ws2.Cell(row2, 8).Value = r;
                        ws2.Cell(row2, 8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

                        ws2.Cell(row2, 9).Value = test.Price;
                        ws2.Cell(row2, 9).Style.NumberFormat.Format = "#,##0";
                        ws2.Cell(row2, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                        string note = string.IsNullOrWhiteSpace(p.Interpretation) ? (test.Comments ?? "-") : p.Interpretation.Replace("\n", " ");
                        ws2.Cell(row2, 10).Value = note;
                        ws2.Cell(row2, 10).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

                        for (int c = 1; c <= headers2.Length; c++)
                        {
                            var cell = ws2.Cell(row2, c);
                            cell.Style.Fill.BackgroundColor = bg;
                            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                            cell.Style.Border.OutsideBorderColor = borderColor;
                            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                        }
                        ws2.Row(row2).Height = 20;
                    }
                }
            }

            ws2.Column(1).Width = 8;
            ws2.Column(2).Width = 24;
            ws2.Column(3).Width = 12;
            ws2.Column(4).Width = 36;
            ws2.Column(5).Width = 14;
            ws2.Column(6).Width = 36;
            ws2.Column(7).Width = 16;
            ws2.Column(8).Width = 42;
            ws2.Column(9).Width = 16;
            ws2.Column(10).Width = 50;

            ws2.Range(1, 1, row2, headers2.Length).SetAutoFilter();
            ws2.SheetView.FreezeRows(1);

            // =========================================================
            // SHEET 3: Department Summary & Statistics
            // =========================================================
            var ws3 = workbook.Worksheets.Add("Department Summary");
            ws3.ShowGridLines = true;

            ws3.Range("A1:E1").Merge().Value = $"{(lab.LabName ?? "PASHA LAB").ToUpper()} - DEPARTMENT CATALOG SUMMARY & PRICING";
            ws3.Range("A1:E1").Style.Font.Bold = true;
            ws3.Range("A1:E1").Style.Font.FontSize = 14;
            ws3.Range("A1:E1").Style.Font.FontColor = navyDark;
            ws3.Range("A1:E1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            ws3.Range("A2:E2").Merge().Value = $"Analysis of {templates.Count} Standard Clinical Tests | Generated: {DateTime.Now:dd-MMM-yyyy}";
            ws3.Range("A2:E2").Style.Font.FontSize = 9.5;
            ws3.Range("A2:E2").Style.Font.FontColor = textMuted;
            ws3.Range("A2:E2").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            string[] headers3 = new[]
            {
                "Department / Diagnostic Section",
                "Total Tests",
                "Minimum Rate (PKR)",
                "Maximum Rate (PKR)",
                "Average Rate (PKR)"
            };

            int row3 = 4;
            for (int c = 0; c < headers3.Length; c++)
            {
                var cell = ws3.Cell(row3, c + 1);
                cell.Value = headers3[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontSize = 10;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = tableHeaderBg;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = borderColor;

                if (c == 0)
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                else if (c == 1)
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                else
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }
            ws3.Row(row3).Height = 24;

            int deptSr = 0;
            int startDataRow3 = 5;

            foreach (var g in deptGroups)
            {
                row3++;
                deptSr++;
                bool isZebra = (deptSr % 2 == 0);
                var bg = isZebra ? zebraBg : XLColor.White;

                var prices = g.Select(t => t.Price).ToList();
                double minP = prices.Min();
                double maxP = prices.Max();
                double avgP = prices.Average();

                ws3.Cell(row3, 1).Value = g.Key;
                ws3.Cell(row3, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

                ws3.Cell(row3, 2).Value = g.Count();
                ws3.Cell(row3, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                ws3.Cell(row3, 3).Value = minP;
                ws3.Cell(row3, 3).Style.NumberFormat.Format = "#,##0";
                ws3.Cell(row3, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                ws3.Cell(row3, 4).Value = maxP;
                ws3.Cell(row3, 4).Style.NumberFormat.Format = "#,##0";
                ws3.Cell(row3, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                ws3.Cell(row3, 5).Value = avgP;
                ws3.Cell(row3, 5).Style.NumberFormat.Format = "#,##0.0";
                ws3.Cell(row3, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                for (int c = 1; c <= headers3.Length; c++)
                {
                    var cell = ws3.Cell(row3, c);
                    cell.Style.Fill.BackgroundColor = bg;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = borderColor;
                    cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                }
                ws3.Row(row3).Height = 20;
            }

            row3++;
            ws3.Cell(row3, 1).Value = "TOTAL / OVERALL";
            ws3.Cell(row3, 1).Style.Font.Bold = true;

            ws3.Cell(row3, 2).FormulaA1 = $"SUM(B{startDataRow3}:B{row3 - 1})";
            ws3.Cell(row3, 2).Style.Font.Bold = true;
            ws3.Cell(row3, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            ws3.Cell(row3, 3).FormulaA1 = $"MIN(C{startDataRow3}:C{row3 - 1})";
            ws3.Cell(row3, 3).Style.Font.Bold = true;
            ws3.Cell(row3, 3).Style.NumberFormat.Format = "#,##0";
            ws3.Cell(row3, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

            ws3.Cell(row3, 4).FormulaA1 = $"MAX(D{startDataRow3}:D{row3 - 1})";
            ws3.Cell(row3, 4).Style.Font.Bold = true;
            ws3.Cell(row3, 4).Style.NumberFormat.Format = "#,##0";
            ws3.Cell(row3, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

            ws3.Cell(row3, 5).FormulaA1 = $"AVERAGE(E{startDataRow3}:E{row3 - 1})";
            ws3.Cell(row3, 5).Style.Font.Bold = true;
            ws3.Cell(row3, 5).Style.NumberFormat.Format = "#,##0.0";
            ws3.Cell(row3, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

            for (int c = 1; c <= headers3.Length; c++)
            {
                var cell = ws3.Cell(row3, c);
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
                cell.Style.Border.TopBorder = XLBorderStyleValues.Medium;
                cell.Style.Border.BottomBorder = XLBorderStyleValues.Double;
                cell.Style.Border.OutsideBorderColor = borderColor;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            }
            ws3.Row(row3).Height = 22;

            ws3.Column(1).Width = 34;
            ws3.Column(2).Width = 16;
            ws3.Column(3).Width = 22;
            ws3.Column(4).Width = 22;
            ws3.Column(5).Width = 22;

            string? dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            workbook.SaveAs(outputPath);
            return outputPath;
        }
    }
}
