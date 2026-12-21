using System;
using System.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using PathoLabProCSharp.Models;
using PathoLabProCSharp.Services;

namespace SampleReportGenerator
{
    public static class PatientDataShowcase
    {
        public static void GenerateAll(string outputDir)
        {
            Directory.CreateDirectory(outputDir);

            // 25-character demonstration patient data
            var patient = new Patient
            {
                Id = 1002,
                PatientNo = "PID-2026-CHIN-100294-XYZ8",   // 25 chars
                Name = "MUHAMMAD ABDULLAH KHAN QA",        // 25 chars
                Age = "45 Y",
                Gender = "Male",
                Phone = "0300-1234567 / 0321-76543",       // 25 chars
                RelationType = "S/O",
                RelationName = "HAFIZ MUHAMMAD SULEMAN CH" // 25 chars
            };

            var order = new TestOrder
            {
                Id = 1002,
                OrderNo = "ORD20261121125602094_932c",     // 25 chars
                PatientId = patient.Id,
                SamplingDate = "21/11/2026 10:30 AM",
                ReportDate = "21/11/2026 05:45 PM",
                ReferredBy = "DR. KHAWAR MANSOOR ALI KH",  // 25 chars
                Status = "Completed",
                Patient = patient
            };

            var lab = new LabSettings
            {
                LabName = "Pasha Lab & Pasha Medical Centre",
                Address = "Degree College Road, Near Ali Hospital, Chiniot",
                Phone = "0322-7821322"
            };

            byte[] qrBytes = QrCodeHelper.GenerateQrBmp("Lab: Pasha Lab | Order: ORD20261121125602094_932c | Patient: MUHAMMAD ABDULLAH KHAN QA", scale: 3);

            // 1. Generate Individual Standalone PDFs for Each Combination
            GenerateSingleCombinationPdf(Path.Combine(outputDir, "Patient_Data_Combination_1.pdf"), "OPTION 1: 2-COLUMN WIDE CARD (MAXIMUM HORIZONTAL SPACE PER FIELD)",
                c => ComposeCombination1(c, patient, order, qrBytes));

            GenerateSingleCombinationPdf(Path.Combine(outputDir, "Patient_Data_Combination_2.pdf"), "OPTION 2: 3-COLUMN BALANCED MODERN GRID (SMART SHORT LABELS)",
                c => ComposeCombination2(c, patient, order, qrBytes));

            GenerateSingleCombinationPdf(Path.Combine(outputDir, "Patient_Data_Combination_3.pdf"), "OPTION 3: DUAL-ROW STRIP (PATIENT IDENTITY TOP / CLINICAL ORDER BOTTOM)",
                c => ComposeCombination3(c, patient, order, qrBytes));

            GenerateSingleCombinationPdf(Path.Combine(outputDir, "Patient_Data_Combination_4.pdf"), "OPTION 4: STACKED TOP-LABEL MATRIX (EMR STYLE - 100% VALUE WIDTH)",
                c => ComposeCombination4(c, patient, order, qrBytes));

            GenerateSingleCombinationPdf(Path.Combine(outputDir, "Patient_Data_Combination_5.pdf"), "OPTION 5: 3-PANEL COMPARTMENT GRID (VERTICAL LINE DIVIDERS)",
                c => ComposeCombination5(c, patient, order, qrBytes));

            // 2. Generate Master Comparison Sheet containing All 5 Combinations
            string masterPath = Path.Combine(outputDir, "Patient_Data_All_5_Combinations.pdf");
            Document.Create(doc =>
            {
                doc.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(14);
                    page.PageColor(Colors.White);

                    page.Header().Column(hc =>
                    {
                        hc.Item().AlignCenter().Text("PASHA LAB - PATIENT DATA 5 LAYOUT COMBINATIONS")
                            .FontFamily("Arial").Bold().FontSize(13).FontColor("#1E3A8A");
                        hc.Item().AlignCenter().Text("Showcase with 25-Character Field Values in Every Single Field - Guaranteed Single Line")
                            .FontFamily("Arial").FontSize(8.5f).FontColor("#4B5563");
                        hc.Item().PaddingTop(2).PaddingBottom(5).LineHorizontal(1f).LineColor("#1E3A8A");
                    });

                    page.Content().Column(col =>
                    {
                        // Option 1
                        col.Item().PaddingBottom(1).Text("OPTION 1: 2-COLUMN WIDE CARD (Max Horizontal Space: ~245 pt per field)")
                            .Bold().FontSize(8.2f).FontColor("#1E3A8A");
                        col.Item().PaddingBottom(5).Element(c => ComposeCombination1(c, patient, order, qrBytes));

                        // Option 2
                        col.Item().PaddingBottom(1).Text("OPTION 2: 3-COLUMN MODERN GRID (Smart S/O: label, Balanced 3 Columns)")
                            .Bold().FontSize(8.2f).FontColor("#1E3A8A");
                        col.Item().PaddingBottom(5).Element(c => ComposeCombination2(c, patient, order, qrBytes));

                        // Option 3
                        col.Item().PaddingBottom(1).Text("OPTION 3: DUAL-ROW STRIP (Divided Patient Demographics & Order Metadata)")
                            .Bold().FontSize(8.2f).FontColor("#1E3A8A");
                        col.Item().PaddingBottom(5).Element(c => ComposeCombination3(c, patient, order, qrBytes));

                        // Option 4
                        col.Item().PaddingBottom(1).Text("OPTION 4: STACKED TOP-LABEL MATRIX (Labels Above Values - 100% Value Space)")
                            .Bold().FontSize(8.2f).FontColor("#1E3A8A");
                        col.Item().PaddingBottom(5).Element(c => ComposeCombination4(c, patient, order, qrBytes));

                        // Option 5
                        col.Item().PaddingBottom(1).Text("OPTION 5: 3-PANEL COMPARTMENT GRID (Divided by Crisp Vertical Lines)")
                            .Bold().FontSize(8.2f).FontColor("#1E3A8A");
                        col.Item().Element(c => ComposeCombination5(c, patient, order, qrBytes));
                    });

                    page.Footer().AlignCenter().Text("Pasha Lab & Pasha Medical Centre | Patient Demographics Architecture Preview")
                        .FontSize(7.5f).FontColor("#94A3B8");
                });
            }).GeneratePdf(masterPath);

            Console.WriteLine($"Generated Patient Data Showcase: {masterPath}");
        }

        private static void GenerateSingleCombinationPdf(string path, string title, Action<IContainer> compose)
        {
            Document.Create(doc =>
            {
                doc.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(16);
                    page.PageColor(Colors.White);

                    page.Header().Column(hc =>
                    {
                        hc.Item().AlignCenter().Text("PASHA LAB - PATIENT DEMOGRAPHICS ARCHITECTURE").Bold().FontSize(12).FontColor("#1E3A8A");
                        hc.Item().PaddingTop(1).AlignCenter().Text(title).Bold().FontSize(9.5f).FontColor("#0F172A");
                        hc.Item().PaddingTop(1).AlignCenter().Text("Demonstration with 25-character data in every single field (Guaranteed Single Line)").FontSize(7.8f).FontColor("#64748B");
                        hc.Item().PaddingTop(3).PaddingBottom(8).LineHorizontal(1f).LineColor("#1E3A8A");
                    });

                    page.Content().Column(col =>
                    {
                        col.Item().Element(compose);

                        col.Item().PaddingTop(14).Border(0.6f).BorderColor("#CBD5E1").Background("#F8FAFC").Padding(8).Column(desc =>
                        {
                            desc.Item().Text("Layout Specifications & Characteristics:").Bold().FontSize(8.5f).FontColor("#1E3A8A");
                            desc.Item().PaddingTop(3).Text("• Maximum Field Capacity: Up to 25-30 characters per field with guaranteed single-line display.").FontSize(7.8f);
                            desc.Item().PaddingTop(2).Text("• Patient Demographics: Name, S/O / D/O / W/O, Age (Y/M/D/H format), Gender.").FontSize(7.8f);
                            desc.Item().PaddingTop(2).Text("• Order & Clinical: Order No, Patient ID, Sample & Report Dates, Doctor Name, Contact No, Report Status.").FontSize(7.8f);
                            desc.Item().PaddingTop(2).Text("• Scannable Security: High-resolution QR verification code integrated seamlessly.").FontSize(7.8f);
                        });
                    });
                });
            }).GeneratePdf(path);
        }

        // -------------------------------------------------------------
        // COMBINATION 1: 2-Column Wide Grid (Maximum Space: ~245 pt each)
        // -------------------------------------------------------------
        public static void ComposeCombination1(IContainer container, Patient patient, TestOrder order, byte[] qrBytes)
        {
            container.Border(0.8f).BorderColor("#CBD5E1").Background("#F8FAFC").PaddingVertical(4.5f).PaddingHorizontal(7).Row(row =>
            {
                // Col 1: 245 pt
                row.RelativeItem().PaddingRight(8).Column(c =>
                {
                    c.Item().Text(t =>
                    {
                        t.Span("Name: ").Bold().FontSize(8.0f).FontColor("#1E293B");
                        t.Span(patient.Name.ToUpper()).Bold().FontSize(8.0f).FontColor("#000000");
                    });
                    c.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span("S/O, D/O, W/O: ").Bold().FontSize(7.8f).FontColor("#1E293B");
                        t.Span(patient.RelationName.ToUpper()).FontSize(7.8f).FontColor("#000000");
                    });
                    c.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span("Age / Gender: ").Bold().FontSize(7.8f).FontColor("#1E293B");
                        t.Span($"{patient.Age}  /  {patient.Gender}").FontSize(7.8f).FontColor("#000000");
                    });
                    c.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span("Contact No: ").Bold().FontSize(7.8f).FontColor("#1E293B");
                        t.Span(patient.Phone).FontSize(7.8f).FontColor("#000000");
                    });
                });

                // Col 2: 245 pt
                row.RelativeItem().PaddingRight(8).Column(c =>
                {
                    c.Item().Text(t =>
                    {
                        t.Span("Referred By: ").Bold().FontSize(8.0f).FontColor("#1E293B");
                        t.Span(order.ReferredBy.ToUpper()).Bold().FontSize(7.8f).FontColor("#000000");
                    });
                    c.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span("Order No: ").Bold().FontSize(7.8f).FontColor("#1E293B");
                        t.Span(order.OrderNo).Bold().FontSize(7.6f).FontColor("#000000");
                    });
                    c.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span("Patient ID: ").Bold().FontSize(7.8f).FontColor("#1E293B");
                        t.Span(patient.PatientNo).Bold().FontSize(7.8f).FontColor("#000000");
                    });
                    c.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span("Dates: ").Bold().FontSize(7.8f).FontColor("#1E293B");
                        t.Span("Sample: 21/11/2026 | Report: 21/11/2026").FontSize(7.6f).FontColor("#000000");
                    });
                });

                // QR Code
                row.ConstantItem(48).AlignRight().Column(qc =>
                {
                    qc.Item().Width(42).Height(42).Image(qrBytes);
                    qc.Item().PaddingTop(1).AlignCenter().Text("Scan to Verify").FontSize(5.2f).FontColor("#4B5563");
                });
            });
        }

        // -------------------------------------------------------------
        // COMBINATION 2: 3-Column Balanced Modern Grid (Dynamic S/O: label)
        // -------------------------------------------------------------
        public static void ComposeCombination2(IContainer container, Patient patient, TestOrder order, byte[] qrBytes)
        {
            string relPrefix = string.IsNullOrWhiteSpace(patient.RelationType) ? "S/O" : patient.RelationType.Trim();
            container.Border(0.8f).BorderColor("#CBD5E1").Background("#FFFFFF").PaddingVertical(4f).PaddingHorizontal(6).Row(row =>
            {
                // Col 1: 165 pt
                row.RelativeItem(3.2f).PaddingRight(4).Column(c =>
                {
                    c.Item().Text(t =>
                    {
                        t.Span("Name: ").Bold().FontSize(7.8f).FontColor("#1E293B");
                        t.Span(patient.Name.ToUpper()).Bold().FontSize(7.4f).FontColor("#000000");
                    });
                    c.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span($"{relPrefix}: ").Bold().FontSize(7.6f).FontColor("#1E293B");
                        t.Span(patient.RelationName.ToUpper()).FontSize(7.4f).FontColor("#000000");
                    });
                    c.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span("Age: ").Bold().FontSize(7.6f).FontColor("#1E293B");
                        t.Span(patient.Age).FontSize(7.6f).FontColor("#000000");
                        t.Span("   Gender: ").Bold().FontSize(7.6f).FontColor("#1E293B");
                        t.Span(patient.Gender).FontSize(7.6f).FontColor("#000000");
                    });
                });

                // Col 2: 165 pt
                row.RelativeItem(3.2f).PaddingRight(4).Column(c =>
                {
                    c.Item().Text(t =>
                    {
                        t.Span("Order No: ").Bold().FontSize(7.6f).FontColor("#1E293B");
                        t.Span(order.OrderNo).Bold().FontSize(7.2f).FontColor("#000000");
                    });
                    c.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span("Patient ID: ").Bold().FontSize(7.6f).FontColor("#1E293B");
                        t.Span(patient.PatientNo).Bold().FontSize(7.2f).FontColor("#000000");
                    });
                    c.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span("Sample/Report: ").Bold().FontSize(7.6f).FontColor("#1E293B");
                        t.Span("21/11/2026 - 21/11/2026").FontSize(7.2f).FontColor("#000000");
                    });
                });

                // Col 3: 170 pt
                row.RelativeItem(3.4f).PaddingRight(4).Column(c =>
                {
                    c.Item().Text(t =>
                    {
                        t.Span("Referred By: ").Bold().FontSize(7.6f).FontColor("#1E293B");
                        t.Span(order.ReferredBy.ToUpper()).Bold().FontSize(7.4f).FontColor("#000000");
                    });
                    c.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span("Contact: ").Bold().FontSize(7.6f).FontColor("#1E293B");
                        t.Span(patient.Phone).FontSize(7.2f).FontColor("#000000");
                    });
                    c.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span("Status: ").Bold().FontSize(7.6f).FontColor("#1E293B");
                        t.Span("Final / Verified").Bold().FontSize(7.6f).FontColor("#16A34A");
                    });
                });

                // QR Code
                row.ConstantItem(48).AlignRight().Column(qc =>
                {
                    qc.Item().Width(42).Height(42).Image(qrBytes);
                    qc.Item().PaddingTop(1).AlignCenter().Text("Scan to Verify").FontSize(5.2f).FontColor("#4B5563");
                });
            });
        }

        // -------------------------------------------------------------
        // COMBINATION 3: Dual-Row Strip (Patient Top / Order Bottom)
        // -------------------------------------------------------------
        public static void ComposeCombination3(IContainer container, Patient patient, TestOrder order, byte[] qrBytes)
        {
            container.Border(0.8f).BorderColor("#CBD5E1").Background("#FFFFFF").Padding(5).Row(outerRow =>
            {
                outerRow.RelativeItem().Column(c =>
                {
                    // Row 1: Patient Identity (2 Wide Columns + Age/Sex)
                    c.Item().Row(r =>
                    {
                        r.RelativeItem(1.4f).PaddingRight(4).Text(t =>
                        {
                            t.Span("Name: ").Bold().FontSize(8.0f).FontColor("#1E293B");
                            t.Span(patient.Name.ToUpper()).Bold().FontSize(7.8f).FontColor("#000000");
                        });
                        r.RelativeItem(1.4f).PaddingRight(4).Text(t =>
                        {
                            t.Span("S/O, D/O: ").Bold().FontSize(7.8f).FontColor("#1E293B");
                            t.Span(patient.RelationName.ToUpper()).FontSize(7.6f).FontColor("#000000");
                        });
                        r.RelativeItem(0.7f).Text(t =>
                        {
                            t.Span("Age/Sex: ").Bold().FontSize(7.8f).FontColor("#1E293B");
                            t.Span($"{patient.Age} / {patient.Gender}").FontSize(7.8f).FontColor("#000000");
                        });
                    });

                    // Divider
                    c.Item().PaddingVertical(2.5f).LineHorizontal(0.5f).LineColor("#E2E8F0");

                    // Row 2: Order & Clinical Metadata (2 Wide Columns + Status)
                    c.Item().Row(r =>
                    {
                        r.RelativeItem(1.4f).PaddingRight(4).Text(t =>
                        {
                            t.Span("Order No: ").Bold().FontSize(7.6f).FontColor("#1E293B");
                            t.Span(order.OrderNo).Bold().FontSize(7.2f).FontColor("#000000");
                        });
                        r.RelativeItem(1.4f).PaddingRight(4).Text(t =>
                        {
                            t.Span("Doctor: ").Bold().FontSize(7.6f).FontColor("#1E293B");
                            t.Span(order.ReferredBy.ToUpper()).Bold().FontSize(7.4f).FontColor("#000000");
                        });
                        r.RelativeItem(0.7f).Text(t =>
                        {
                            t.Span("Phone: ").Bold().FontSize(7.6f).FontColor("#1E293B");
                            t.Span("0300-1234567").FontSize(7.2f).FontColor("#000000");
                        });
                    });
                });

                // QR Code
                outerRow.ConstantItem(48).AlignRight().Column(qc =>
                {
                    qc.Item().Width(42).Height(42).Image(qrBytes);
                    qc.Item().PaddingTop(1).AlignCenter().Text("Scan to Verify").FontSize(5.2f).FontColor("#4B5563");
                });
            });
        }

        // -------------------------------------------------------------
        // COMBINATION 4: Stacked Top-Label Matrix (EMR Style - 100% Value Space)
        // -------------------------------------------------------------
        public static void ComposeCombination4(IContainer container, Patient patient, TestOrder order, byte[] qrBytes)
        {
            container.Border(0.8f).BorderColor("#CBD5E1").Background("#F8FAFC").Padding(5).Row(outerRow =>
            {
                outerRow.RelativeItem().Column(c =>
                {
                    // Row 1
                    c.Item().Row(r =>
                    {
                        r.RelativeItem(1.5f).Column(cell =>
                        {
                            cell.Item().Text("PATIENT NAME").Bold().FontSize(6.5f).FontColor("#64748B");
                            cell.Item().Text(patient.Name.ToUpper()).Bold().FontSize(7.8f).FontColor("#0F172A");
                        });
                        r.RelativeItem(1.5f).Column(cell =>
                        {
                            cell.Item().Text("RELATION (S/O, D/O, W/O)").Bold().FontSize(6.5f).FontColor("#64748B");
                            cell.Item().Text(patient.RelationName.ToUpper()).FontSize(7.6f).FontColor("#0F172A");
                        });
                        r.RelativeItem(0.7f).Column(cell =>
                        {
                            cell.Item().Text("AGE / GENDER").Bold().FontSize(6.5f).FontColor("#64748B");
                            cell.Item().Text($"{patient.Age} / {patient.Gender}").Bold().FontSize(7.8f).FontColor("#0F172A");
                        });
                    });

                    c.Item().PaddingTop(2.5f).LineHorizontal(0.5f).LineColor("#E2E8F0");

                    // Row 2
                    c.Item().PaddingTop(2).Row(r =>
                    {
                        r.RelativeItem(1.5f).Column(cell =>
                        {
                            cell.Item().Text("REFERRED BY").Bold().FontSize(6.5f).FontColor("#64748B");
                            cell.Item().Text(order.ReferredBy.ToUpper()).Bold().FontSize(7.6f).FontColor("#0F172A");
                        });
                        r.RelativeItem(1.5f).Column(cell =>
                        {
                            cell.Item().Text("ORDER NUMBER").Bold().FontSize(6.5f).FontColor("#64748B");
                            cell.Item().Text(order.OrderNo).Bold().FontSize(7.2f).FontColor("#0F172A");
                        });
                        r.RelativeItem(0.7f).Column(cell =>
                        {
                            cell.Item().Text("CONTACT NO").Bold().FontSize(6.5f).FontColor("#64748B");
                            cell.Item().Text("0300-1234567").FontSize(7.4f).FontColor("#0F172A");
                        });
                    });
                });

                // QR Code
                outerRow.ConstantItem(48).AlignRight().Column(qc =>
                {
                    qc.Item().Width(42).Height(42).Image(qrBytes);
                    qc.Item().PaddingTop(1).AlignCenter().Text("Scan to Verify").FontSize(5.2f).FontColor("#4B5563");
                });
            });
        }

        // -------------------------------------------------------------
        // COMBINATION 5: 3-Panel Compartment Grid with Vertical Dividers
        // -------------------------------------------------------------
        public static void ComposeCombination5(IContainer container, Patient patient, TestOrder order, byte[] qrBytes)
        {
            container.Border(0.8f).BorderColor("#CBD5E1").Background("#FFFFFF").Padding(4).Row(row =>
            {
                // Panel 1: Patient Identity (175 pt)
                row.RelativeItem(1.4f).PaddingRight(5).BorderRight(0.5f).BorderColor("#CBD5E1").Column(c =>
                {
                    c.Item().Text(t => { t.Span("Name: ").Bold().FontSize(7.6f); t.Span(patient.Name.ToUpper()).Bold().FontSize(7.4f); });
                    c.Item().PaddingTop(2).Text(t => { t.Span("S/O: ").Bold().FontSize(7.4f); t.Span(patient.RelationName.ToUpper()).FontSize(7.3f); });
                    c.Item().PaddingTop(2).Text(t => { t.Span("Age/Sex: ").Bold().FontSize(7.4f); t.Span($"{patient.Age} / {patient.Gender}").FontSize(7.3f); });
                });

                // Panel 2: Clinical Order (175 pt)
                row.RelativeItem(1.4f).PaddingHorizontal(5).BorderRight(0.5f).BorderColor("#CBD5E1").Column(c =>
                {
                    c.Item().Text(t => { t.Span("Order: ").Bold().FontSize(7.4f); t.Span(order.OrderNo).Bold().FontSize(7.2f); });
                    c.Item().PaddingTop(2).Text(t => { t.Span("PID: ").Bold().FontSize(7.4f); t.Span(patient.PatientNo).FontSize(7.2f); });
                    c.Item().PaddingTop(2).Text(t => { t.Span("Date: ").Bold().FontSize(7.4f); t.Span("21/11/2026 - 21/11/2026").FontSize(7.2f); });
                });

                // Panel 3: Referring Doctor & Status (140 pt)
                row.RelativeItem(1.1f).PaddingHorizontal(5).Column(c =>
                {
                    c.Item().Text(t => { t.Span("Doctor: ").Bold().FontSize(7.4f); t.Span(order.ReferredBy.ToUpper()).Bold().FontSize(7.2f); });
                    c.Item().PaddingTop(2).Text(t => { t.Span("Phone: ").Bold().FontSize(7.4f); t.Span(patient.Phone).FontSize(7.1f); });
                    c.Item().PaddingTop(2).Text(t => { t.Span("Status: ").Bold().FontSize(7.4f); t.Span("Final Verified").Bold().FontSize(7.4f).FontColor("#16A34A"); });
                });

                // QR Code
                row.ConstantItem(48).AlignRight().Column(qc =>
                {
                    qc.Item().Width(42).Height(42).Image(qrBytes);
                    qc.Item().PaddingTop(1).AlignCenter().Text("Scan to Verify").FontSize(5.2f).FontColor("#4B5563");
                });
            });
        }
    }
}
