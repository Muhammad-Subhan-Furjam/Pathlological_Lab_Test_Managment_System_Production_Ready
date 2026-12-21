using System;
using System.IO;
using ClosedXML.Excel;

namespace SampleReportGenerator
{
    public static class ExcelFontReportGenerator
    {
        public static void GenerateExcel(string outputPath)
        {
            using var workbook = new XLWorkbook();

            // =====================================================================
            // SHEET 1: Report & Receipt Font Sizes (Simple Non-Technical Guide)
            // =====================================================================
            var ws = workbook.Worksheets.Add("Report Font Sizes");
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
            ws.ShowGridLines = true;
            ws.SheetView.FreezeRows(4);

            // 1. Title Banner
            ws.Range("A1:G1").Merge();
            var titleCell = ws.Cell("A1");
            titleCell.Value = "PASHA LAB - UPDATED REPORT & RECEIPT FONT SIZES GUIDE";
            titleCell.Style.Font.Bold = true;
            titleCell.Style.Font.FontSize = 14;
            titleCell.Style.Font.FontColor = XLColor.White;
            titleCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E3A8A");
            titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            titleCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws.Row(1).Height = 32;

            // Subtitle
            ws.Range("A2:G2").Merge();
            var subCell = ws.Cell("A2");
            subCell.Value = "Simple guide to text sizes, colors, one-line auto-sizing (short text = larger, long text = smaller), and centered layout";
            subCell.Style.Font.Italic = true;
            subCell.Style.Font.FontSize = 10;
            subCell.Style.Font.FontColor = XLColor.FromHtml("#334155");
            subCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");
            subCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            subCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws.Row(2).Height = 22;

            // 2. Table Column Headers (Row 4)
            string[] headers = new[]
            {
                "Report Section",
                "Item on Report",
                "Font Size Range",
                "Text Style",
                "Color on Paper",
                "Stays on One Line?",
                "Simple Explanation / Where It Appears"
            };

            for (int col = 0; col < headers.Length; col++)
            {
                var cell = ws.Cell(4, col + 1);
                cell.Value = headers[col];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontSize = 10;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E3A8A");
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Alignment.WrapText = true;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
                cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#0F172A");
            }
            ws.Row(4).Height = 26;

            // 3. Updated Data Rows matching current software implementation
            var data = new (string Section, string Item, string Size, string Style, string Color, string OneLine, string Desc)[]
            {
                // Top Headings & Department
                ("Department & Titles", "Main Top Banner Title", "7 pt to 12.5 pt", "Bold", "Navy Blue", "Yes - Always one line (Centered)", "Top heading such as 'PATHOLOGY LABORATORY REPORT' or single department name. Printed in the middle; scales larger when short and smaller if long."),
                ("Department & Titles", "Department Section Banner", "6 pt to 10.8 pt", "Bold", "Navy Blue", "Yes - Always one line (Centered)", "Printed in the middle of the light-blue bar (e.g. 'Department of Chemistry', 'Department of Haematology'). Test names are removed from headings."),
                ("Department & Titles", "Receipt Title Banner", "11.5 pt", "Bold", "Navy Blue", "Yes - Always one line (Centered)", "'OFFICIAL CASH RECEIPT & TEST INVOICE' heading printed at the top middle of every receipt."),

                // Test Results Table
                ("Test Results Table", "Result Column Header ('RESULT')", "12 pt", "Bold", "Navy Blue", "Yes - Always one line", "Header for the Results column. Kept at 12 pt bold so it matches the patient's result values."),
                ("Test Results Table", "Other Table Headers (Test, Flag, Unit, Normal Value)", "9.5 pt", "Semi-Bold", "Navy Blue", "Yes - Always one line", "Top headers of the results table: 'TEST', 'FLAG', 'UNIT', and 'NORMAL VALUE'."),
                ("Test Results Table", "Test Result Value (Normal)", "4.8 pt to 12.5 pt", "Bold", "Black", "Yes - Always one line", "Normal test numbers (e.g. 66, 0.4, 7,500) appear large (up to 12.5 pt bold) for easy reading; longer text results shrink gently to fit one line."),
                ("Test Results Table", "Test Result Value (Abnormal)", "4.8 pt to 12.5 pt", "Bold", "Red", "Yes - Always one line", "High, Low, Positive, or Non Compatible results stand out in bold red (up to 12.5 pt when short, smaller if text is long)."),
                ("Test Results Table", "Test & Parameter Names", "4.2 pt to 11.2 pt", "Normal", "Dark Gray / Black", "Yes - Always one line", "Test or parameter name (supports numbers, letters, or symbols at the start). Short names appear larger; long names shrink automatically onto one line."),
                ("Test Results Table", "Alert Badges ([HIGH], [LOW], [Non Compatible])", "4.8 pt to 10.8 pt", "Bold", "Red", "Yes - Always one line", "Red warning label beside out-of-range values. Larger for short words, scales smaller automatically for longer labels."),
                ("Test Results Table", "Normal Badges (Normal, Negative, Compatible)", "4.8 pt to 10.8 pt", "Normal", "Green", "Yes - Always one line", "Clear medical green label indicating healthy / normal findings on a single line."),
                ("Test Results Table", "Units of Measurement", "4.6 pt to 10.8 pt", "Normal", "Medium Gray", "Yes - Always one line", "Units like mg/dl, U/L, %, or mm/1st Hrs. (ESR). Larger for short units, automatically smaller for longer units."),
                ("Test Results Table", "Normal Value / Reference Range", "4.5 pt to 11.2 pt", "Normal", "Medium Gray", "Yes - Always one line", "Healthy reference range (e.g. 60-100, CH 98-279). Stays on the exact same row and line as its test."),

                // Patient Information Box (Exact 3-Column Order)
                ("Patient Box (Col 1)", "Patient Name", "3.5 pt to 10 pt", "Bold", "Black", "Yes - Always one line", "1st item in Column 1. Short names print large (up to 10 pt bold); very long names shrink smoothly onto one single line."),
                ("Patient Box (Col 1)", "S/O, D/O, W/O (Relation Name)", "3.5 pt to 9.2 pt", "Normal (Bold Label)", "Black", "Yes - Always one line", "2nd item in Column 1. Father or husband's name. Dynamically scales smaller for very long names so it never breaks to line 2."),
                ("Patient Box (Col 1)", "Age", "3.5 pt to 9.8 pt", "Normal (Bold Label)", "Black", "Yes - Always one line", "3rd item in Column 1. Supports Years (45 Y), Months (6 M), Days (15 D), or Hours (18 H)."),
                ("Patient Box (Col 1)", "Gender", "3.5 pt to 9.8 pt", "Normal (Bold Label)", "Black", "Yes - Always one line", "4th item in Column 1. Displays Male or Female on a single line."),
                ("Patient Box (Col 2)", "Patient ID", "3.5 pt to 10 pt", "Bold", "Black", "Yes - Always one line", "1st item in Column 2. Short IDs (e.g. 1002) appear large (10 pt bold); long IDs scale down neatly onto one line."),
                ("Patient Box (Col 2)", "Contact No", "3.5 pt to 9.5 pt", "Normal (Bold Label)", "Black", "Yes - Always one line", "2nd item in Column 2. Patient phone number(s) scaled cleanly to stay on one line."),
                ("Patient Box (Col 2)", "Sample Date", "3.5 pt to 9.5 pt", "Normal (Bold Label)", "Black", "Yes - Always one line", "3rd item in Column 2. Date & time sample was collected."),
                ("Patient Box (Col 2)", "Report Date", "3.5 pt to 9.5 pt", "Normal (Bold Label)", "Black", "Yes - Always one line", "4th item in Column 2. Date & time report was generated or finalized."),
                ("Patient Box (Col 3)", "Referred By (Doctor Name)", "3.5 pt to 9.8 pt", "Bold", "Black", "Yes - Always one line", "1st item in Column 3. Doctor name (large when short like SELF, scales smaller when long) on a single line."),
                ("Patient Box (Col 3)", "Order No", "3.5 pt to 9.5 pt", "Bold", "Black", "Yes - Always one line", "2nd item in Column 3. Lab order reference number, scaled dynamically so long order numbers stay on one line."),
                ("Patient Box (Col 3)", "Report Status", "3.5 pt to 9.8 pt", "Bold", "Green", "Yes - Always one line", "3rd item in Column 3. Shows 'Final / Verified' in green."),
                ("Patient Box (Col 4)", "QR Verification Caption", "5.5 pt", "Normal", "Medium Gray", "Yes - Centered under QR", "'Scan to Verify' caption under the lab verification QR code."),

                // Advice, Transfusion & Receipt
                ("Doctor's Advice & Notes", "Advice & Clinical Interpretation", "10.5 pt (Fixed)", "Bold Label + Normal Text", "Black / Dark Gray", "No - Wraps naturally to next line", "Doctor's clinical advice and notes always print at a clear fixed 10.5 pt and move cleanly to the next line when needed."),
                ("Doctor's Advice & Notes", "HbA1c Explanatory Note", "9.5 pt", "Normal", "Dark Gray", "Paragraph above chart", "Standard clinical diabetes guidance note shown directly above the Diabetes Control Chart on HbA1c reports."),
                ("Transfusion / Cross Match", "Donor & Recipient Headers", "10.5 pt", "Bold", "Navy Blue", "Yes - Always one line", "'DONOR INFORMATION' and 'PATIENT / RECIPIENT INFORMATION' section titles."),
                ("Transfusion / Cross Match", "Donor & Recipient Details", "3.5 pt to 11 pt", "Normal & Bold", "Black", "Yes - Always one line", "Donor Name, CNIC, Contact, Blood Group & Compatibility status; auto-scales larger for short text and smaller for long text."),
                ("Official Cash Receipt", "Receipt Headers (Sr #, Test, Dept, Rate, Qty, Total)", "9 pt", "Bold", "Navy Blue", "Yes - Always one line", "Column titles in the itemized cash receipt table."),
                ("Official Cash Receipt", "Test Name & Department Columns", "4.5 pt to 11 pt", "Bold / Normal", "Dark Gray / Medium Gray", "Yes - Always one line", "Test description (up to 11 pt bold) and department name (up to 10.5 pt); shrinks dynamically for long names."),
                ("Official Cash Receipt", "Rate, Qty & Total Amounts", "5 pt to 11.2 pt", "Normal / Bold", "Medium Gray / Black", "Yes - Always one line", "Fee per test, quantity, and row total on the receipt."),
                ("Official Cash Receipt", "Payment Status & Financial Totals", "5.5 pt to 12 pt", "Bold", "Green / Red / Black", "Yes - Always one line", "Payment status badge (11 pt), Subtotal (10.5 pt), Net Total & Paid (11 pt), and Balance Due (12 pt); shrinks if amounts are very large.")
            };

            int startRow = 5;
            for (int i = 0; i < data.Length; i++)
            {
                int r = startRow + i;
                var rowData = data[i];

                ws.Cell(r, 1).Value = rowData.Section;
                ws.Cell(r, 2).Value = rowData.Item;
                ws.Cell(r, 3).Value = rowData.Size;
                ws.Cell(r, 4).Value = rowData.Style;
                ws.Cell(r, 5).Value = rowData.Color;
                ws.Cell(r, 6).Value = rowData.OneLine;
                ws.Cell(r, 7).Value = rowData.Desc;

                var bg = (i % 2 == 0) ? XLColor.FromHtml("#F8FAFC") : XLColor.White;
                for (int c = 1; c <= 7; c++)
                {
                    ws.Cell(r, c).Style.Fill.BackgroundColor = bg;
                    ws.Cell(r, c).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    ws.Cell(r, c).Style.Border.OutsideBorderColor = XLColor.FromHtml("#E2E8F0");
                    ws.Cell(r, c).Style.Font.FontSize = 9.5;
                    ws.Cell(r, c).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    ws.Cell(r, c).Style.Alignment.WrapText = true;
                }

                ws.Cell(r, 1).Style.Font.Bold = true;
                ws.Cell(r, 1).Style.Font.FontColor = XLColor.FromHtml("#1E3A8A");

                ws.Cell(r, 2).Style.Font.Bold = true;
                ws.Cell(r, 2).Style.Font.FontColor = XLColor.FromHtml("#0F172A");

                ws.Cell(r, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(r, 3).Style.Font.Bold = true;
                ws.Cell(r, 3).Style.Font.FontColor = XLColor.FromHtml("#1E3A8A");
                ws.Cell(r, 3).Style.Fill.BackgroundColor = (i % 2 == 0) ? XLColor.FromHtml("#EFF6FF") : XLColor.FromHtml("#F8FAFC");

                ws.Cell(r, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                ws.Cell(r, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                if (rowData.Color.Contains("Red"))
                    ws.Cell(r, 5).Style.Font.FontColor = XLColor.FromHtml("#DC2626");
                else if (rowData.Color.Contains("Green"))
                    ws.Cell(r, 5).Style.Font.FontColor = XLColor.FromHtml("#16A34A");
                else if (rowData.Color.Contains("Navy"))
                    ws.Cell(r, 5).Style.Font.FontColor = XLColor.FromHtml("#1E3A8A");

                ws.Cell(r, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(r, 6).Style.Font.Bold = true;
                if (rowData.OneLine.StartsWith("Yes"))
                    ws.Cell(r, 6).Style.Font.FontColor = XLColor.FromHtml("#15803D");

                ws.Cell(r, 7).Style.Font.FontColor = XLColor.FromHtml("#334155");

                ws.Row(r).Height = rowData.Desc.Length > 105 ? 30 : 23;
            }

            ws.Column(1).Width = 24;
            ws.Column(2).Width = 36;
            ws.Column(3).Width = 17;
            ws.Column(4).Width = 19;
            ws.Column(5).Width = 22;
            ws.Column(6).Width = 28;
            ws.Column(7).Width = 68;

            // =====================================================================
            // SHEET 2: Page Size, Spacing & Printing Defaults Summary
            // =====================================================================
            var ws2 = workbook.Worksheets.Add("Page & Print Settings");
            ws2.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            ws2.PageSetup.PaperSize = XLPaperSize.A4Paper;
            ws2.ShowGridLines = true;

            ws2.Range("A1:C1").Merge();
            var t2 = ws2.Cell("A1");
            t2.Value = "PASHA LAB - PAGE SIZE, SPACING & PRINTING DEFAULTS";
            t2.Style.Font.Bold = true;
            t2.Style.Font.FontSize = 13;
            t2.Style.Font.FontColor = XLColor.White;
            t2.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E3A8A");
            t2.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            t2.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws2.Row(1).Height = 28;

            string[] h2 = { "Setting", "Current Default Value", "How It Works (Simple Explanation)" };
            for (int c = 0; c < h2.Length; c++)
            {
                var cell = ws2.Cell(3, c + 1);
                cell.Value = h2[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontSize = 10;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E3A8A");
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            }
            ws2.Row(3).Height = 24;

            var settingsRows = new (string Name, string Val, string Note)[]
            {
                ("Default Paper Size", "A4 (210 × 297 mm)", "Used automatically when opening or printing a report. You can also switch to 8.25\" × 11.5\", Letter, or Legal in the print window."),
                ("Custom Letterhead Page Size", "8.25\" × 11.5\"", "Updated width from 8.5\" to 8.25\" so reports and receipts match your letterhead width cleanly."),
                ("Default Print Scale", "Actual size (100%)", "Prints at exact 100% real-world size without shrinking. You can still change it in the print dialog."),
                ("Default Print Quality", "1200 dpi", "High-clarity crisp printing quality by default (customizable to 600, 300, or 150 dpi)."),
                ("Page Borders / Margins", "20 pt Left/Right (Vertical Unchanged)", "Safe 20 pt horizontal margins prevent left and right text from getting cut off on physical paper while keeping the full letterhead background and vertical spacing unchanged."),
                ("Space Between Tests", "Compact (Tight Rows)", "Test rows sit closely and neatly together so multiple tests look clean without wide empty gaps."),
                ("Department Heading Alignment", "Middle (Centered)", "Department names such as 'Department of Chemistry' are centered right in the middle of the page."),
                ("Dynamic Text Sizing Rule", "Short = Large, Long = Small", "Short text displays at larger comfortable font sizes; longer names or values automatically shrink onto one line so nothing wraps to a second line.")
            };

            for (int i = 0; i < settingsRows.Length; i++)
            {
                int r = 4 + i;
                ws2.Cell(r, 1).Value = settingsRows[i].Name;
                ws2.Cell(r, 2).Value = settingsRows[i].Val;
                ws2.Cell(r, 3).Value = settingsRows[i].Note;

                var bg = (i % 2 == 0) ? XLColor.FromHtml("#F8FAFC") : XLColor.White;
                for (int c = 1; c <= 3; c++)
                {
                    ws2.Cell(r, c).Style.Fill.BackgroundColor = bg;
                    ws2.Cell(r, c).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    ws2.Cell(r, c).Style.Border.OutsideBorderColor = XLColor.FromHtml("#E2E8F0");
                    ws2.Cell(r, c).Style.Font.FontSize = 10;
                    ws2.Cell(r, c).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    ws2.Cell(r, c).Style.Alignment.WrapText = true;
                }
                ws2.Cell(r, 1).Style.Font.Bold = true;
                ws2.Cell(r, 1).Style.Font.FontColor = XLColor.FromHtml("#1E3A8A");
                ws2.Cell(r, 2).Style.Font.Bold = true;
                ws2.Cell(r, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws2.Cell(r, 2).Style.Font.FontColor = XLColor.FromHtml("#15803D");
                ws2.Row(r).Height = 28;
            }

            ws2.Column(1).Width = 30;
            ws2.Column(2).Width = 28;
            ws2.Column(3).Width = 85;

            workbook.SaveAs(outputPath);
            Console.WriteLine($"Successfully generated Excel file: {outputPath}");
        }
    }
}
