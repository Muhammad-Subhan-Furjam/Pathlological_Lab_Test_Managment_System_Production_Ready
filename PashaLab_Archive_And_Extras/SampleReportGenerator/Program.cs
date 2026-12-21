using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Models;
using PathoLabProCSharp.Services;
using QuestPDF.Infrastructure;

namespace SampleReportGenerator
{
    class Program
    {
        private static readonly Random Rnd = new Random(42); // Seed for reproducible yet randomized data

        private static readonly string[] GenericClinicalAdvices = new[]
        {
            "Results must be correlated clinically with patient history, physical examination, and concurrent therapeutic regimens.",
            "Parameters fall within standard biological reference intervals. Routine periodic screening suggested.",
            "Mild variation noted. Recommended to repeat fasting evaluation after 2 to 3 weeks to confirm baseline stability.",
            "Sample collected and processed under standard laboratory quality control protocol. Correlate with clinical findings.",
            "Values indicate stable metabolic profile. Follow-up consultation with attending physician recommended.",
            "Borderline findings observed. Advise lifestyle review, adequate hydration, and periodic re-evaluation.",
            "Screening test result. Please correlate with previous laboratory records and relevant diagnostic imaging if symptoms persist.",
            "Normal physiological pattern observed for this demographic group. No immediate intervention indicated.",
            "Observed variations may be secondary to physical exertion, dietary status, or medication intake.",
            "Recommend clinical evaluation by the attending physician for appropriate follow-up and management."
        };

        static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--inspect")
            {
                DataInspector.Run();
                return;
            }

            if (args.Length > 0 && args[0] == "--export-excel")
            {
                string outPath = args.Length > 1 ? args[1] : Path.Combine(Directory.GetCurrentDirectory(), "PashaLab_Official_Rate_And_Reference_List.xlsx");
                RateListExcelExporter.GenerateRateListExcel(outPath);
                return;
            }

            if (args.Length > 0 && args[0] == "--only-excel")
            {
                string outPath = args.Length > 1 ? args[1] : Path.Combine(Directory.GetCurrentDirectory(), "report_font_size.xlsx");
                ExcelFontReportGenerator.GenerateExcel(outPath);
                return;
            }

            bool only03 = args.Contains("--only-03", StringComparer.OrdinalIgnoreCase);
            bool verifyMulti = args.Contains("--verify-multiparam", StringComparer.OrdinalIgnoreCase);

            Console.WriteLine("=================================================");
            Console.WriteLine("  PASHA LAB - ALL TESTS SAMPLE REPORT GENERATOR  ");
            Console.WriteLine("=================================================");

            QuestPDF.Settings.License = LicenseType.Community;

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string workspaceDir = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", ".."));
            Console.WriteLine($"Workspace Root: {workspaceDir}");

            // 1. Load Database Templates
            using var db = new PathoLabDbContext();
            var allTemplates = db.TestTemplates
                .Include(t => t.Parameters)
                .OrderBy(t => t.Department)
                .ThenBy(t => t.TestCode)
                .ToList();

            Console.WriteLine($"Loaded {allTemplates.Count} test templates from database.");

            // 2. Mock Patient Information (From User's Exact Case)
            var patient = new Patient
            {
                Id = 1,
                PatientNo = "1002",
                MrNo = "MR-1002",
                Name = "ALI RAZA",
                Age = "45 Y",
                Gender = "Male",
                Phone = "3672-6362463",
                Address = "Degree College Road, Chiniot",
                Cnic = "35401-1234567-1",
                RelationType = "S/O",
                RelationName = "NO",
                CreatedAt = DateTime.Now.AddDays(-1)
            };

            // 3. Mock Test Order (From User's Exact Case: Long Order No & Doctor Name)
            var order = new TestOrder
            {
                Id = 1002,
                OrderNo = "ORD20261121125602094_932c",
                TrId = "TR-1002",
                TrNo = "TR-1002",
                PatientId = patient.Id,
                SamplingDate = "21/11/2026",
                ReportDate = "21/11/2026",
                CollectionTime = "10:30 AM",
                ReportingTime = "01:30 PM",
                RegisteredAt = "Main Lab",
                CreatedAt = DateTime.Now,
                ReferredBy = "DR. KHAWAR MANSOOR ALI KHAN",
                Remarks = "Glycated haemoglobin level of 7.4% reflects fair glycemic control over preceding 8-12 weeks with mild hyperglycemia. Clinical correlation with daily blood glucose monitoring and dietary management advised.",
                Subtotal = 15000,
                Discount = 0,
                NetTotal = 15000,
                PaidAmount = 15000,
                BalanceDue = 0,
                Status = "Completed",
                Patient = patient
            };

            // 4. Lab Settings matching exact laboratory profile
            var lab = db.LabSettings.FirstOrDefault() ?? new LabSettings();
            lab.LabName = "Pasha Labs & Pasha Medical Centre";
            lab.Subtitle = "Accurate & Reliable Diagnostic Services";
            lab.Address = "Degree College Road, Near Ali Hospital, Chiniot";
            lab.Phone = "0322-7821322";
            lab.ConsultantName = "Dr. Najaf Ali Pasha";
            lab.ConsultantDegrees = "M.B.B.S, M.Phil, Ph.D (Consultant Pathologist)";

            // 5. Generate Randomized Results and Customized Clinical Advice for All Tests
            var allResults = new List<TestResult>();
            int adviceIndex = 0;

            foreach (var template in allTemplates)
            {
                var templateResults = new List<TestResult>();
                string adviceText = GetTailoredAdvice(template, ref adviceIndex);

                // Prepare ExtraJson with customized advice
                string extraJson = JsonSerializer.Serialize(new
                {
                    IsCustomized = true,
                    CustomAdvice = adviceText
                });

                bool isFirstParam = true;

                foreach (var param in template.Parameters.OrderBy(p => p.ParamOrder))
                {
                    string resultVal = GenerateRandomValue(template, param);
                    string flag = ClinicalFlagEvaluator.EvaluateFlag(
                        param.ParamName,
                        resultVal,
                        param.NormalRange,
                        param.MinVal,
                        param.MaxVal
                    );

                    var res = new TestResult
                    {
                        OrderId = order.Id,
                        TemplateId = template.Id,
                        ParamId = param.Id,
                        ParamName = param.ParamName,
                        ResultValue = resultVal,
                        Unit = param.Unit ?? "-",
                        NormalRange = string.IsNullOrWhiteSpace(param.NormalRange) ? "-" : param.NormalRange,
                        Flag = flag,
                        ExtraJson = isFirstParam ? extraJson : null // attach advice json to first parameter of the test
                    };

                    templateResults.Add(res);
                    isFirstParam = false;
                }

                // If template had no parameters in DB, generate at least one standard parameter
                if (!templateResults.Any())
                {
                    string fallbackVal = "Negative";
                    string flag = "Normal";
                    templateResults.Add(new TestResult
                    {
                        OrderId = order.Id,
                        TemplateId = template.Id,
                        ParamName = template.TestName,
                        ResultValue = fallbackVal,
                        Unit = "-",
                        NormalRange = "Negative",
                        Flag = flag,
                        ExtraJson = extraJson
                    });
                }

                allResults.AddRange(templateResults);
            }

            // Exclude micro-breakdown parameters for Semen Analysis from table view
            allResults = allResults.Where(r => !r.ParamName.StartsWith("Head:", StringComparison.OrdinalIgnoreCase) &&
                                               !r.ParamName.StartsWith("Mid-Piece:", StringComparison.OrdinalIgnoreCase) &&
                                               !r.ParamName.StartsWith("Tail:", StringComparison.OrdinalIgnoreCase))
                                   .ToList();

            Console.WriteLine($"Generated {allResults.Count} parameter results across {allTemplates.Count} tests.");

            // 6. Ensure Output Directories Exist
            string reportsDir = Path.Combine(workspaceDir, "reports");
            Directory.CreateDirectory(reportsDir);

            var pdfService = new PdfReportService();

            if (verifyMulti)
            {
                string verifyDir = Path.Combine(reportsDir, "verify_multiparam");
                if (Directory.Exists(verifyDir))
                {
                    foreach (var f in Directory.GetFiles(verifyDir)) File.Delete(f);
                }
                Directory.CreateDirectory(verifyDir);

                var multiTemplates = allTemplates
                    .Where(t => t.Parameters.Count >= 2 || t.TestCode == "109" || t.TestName.Contains("HBA1C", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                // Add a 30-parameter stress custom panel too
                var custom30 = new TestTemplate
                {
                    Id = 9950,
                    TestName = "EXTENSIVE 30-PARAMETER PANEL",
                    Department = "CLINICAL BIOCHEMISTRY",
                    TestCode = "CUST-30",
                    Price = 2500,
                    Parameters = new List<TestParameter>()
                };
                var custom30Results = new List<TestResult>();
                for (int k = 1; k <= 30; k++)
                {
                    custom30Results.Add(new TestResult
                    {
                        OrderId = order.Id,
                        TemplateId = custom30.Id,
                        ParamName = $"Parameter {k} Clinical Marker",
                        ResultValue = (10 + k).ToString(),
                        Unit = "mg/dl",
                        NormalRange = "10 - 50",
                        Flag = "Normal"
                    });
                }

                // Generate PDFs with FULL 33-parameter Semen Analysis (as booked in live app) + all panels on 8.25"x11.5"
                var liveDbResults = new List<TestResult>();
                foreach (var t in multiTemplates)
                {
                    foreach (var p in t.Parameters.OrderBy(p => p.ParamOrder))
                    {
                        liveDbResults.Add(new TestResult
                        {
                            OrderId = order.Id,
                            TemplateId = t.Id,
                            ParamId = p.Id,
                            ParamName = p.ParamName,
                            ResultValue = GenerateRandomValue(t, p),
                            Unit = p.Unit ?? "-",
                            NormalRange = string.IsNullOrWhiteSpace(p.NormalRange) ? "-" : p.NormalRange,
                            Flag = "Normal"
                        });
                    }
                }

                foreach (var mt in multiTemplates)
                {
                    var trs = liveDbResults.Where(r => r.TemplateId == mt.Id).ToList();
                    if (!trs.Any()) trs = allResults.Where(r => r.TemplateId == mt.Id).ToList();
                    string safeName = Regex.Replace(mt.TestName, @"[^A-Za-z0-9]+", "_").Trim('_');
                    string outPdf = Path.Combine(verifyDir, $"{mt.TestCode}_{safeName}.pdf");
                    pdfService.GenerateTestReportPdf(order, patient, mt, trs, lab, outPdf, letterheadOnly: false, fullPageZeroMargin: true, useClient85x115: true);
                    Console.WriteLine($"Generated multi-param check ({trs.Count} params): {Path.GetFileName(outPdf)}");
                }

                string customOut = Path.Combine(verifyDir, "CUST30_Custom_Panel.pdf");
                pdfService.GenerateTestReportPdf(order, patient, custom30, custom30Results, lab, customOut, letterheadOnly: false, fullPageZeroMargin: true, useClient85x115: true);
                Console.WriteLine($"Generated multi-param check (30 params): {Path.GetFileName(customOut)}");
                return;
            }

            string sampleReportsDir = Path.Combine(workspaceDir, "Sample reports");
            Directory.CreateDirectory(sampleReportsDir);

            // 6b. Generate Patient Data 5 Combinations Showcase
            Console.WriteLine("\n[Patient Combinations] Generating 5 Patient Data Architecture Layouts...");
            PatientDataShowcase.GenerateAll(reportsDir);

            // 6c. Generate report_font_size.xlsx Reference Guide
            Console.WriteLine("\n[Excel Reference] Generating report_font_size.xlsx...");
            string excelPath = Path.Combine(workspaceDir, "report_font_size.xlsx");
            ExcelFontReportGenerator.GenerateExcel(excelPath);

            // 7. Select Sample Templates: Exact Chemistry Tests from User Screenshot + Core Investigations
            var tGlu = new TestTemplate
            {
                Id = 9101,
                TestName = "7 BLOOD GLUCOSE FASTING",
                Department = "CLINICAL BIOCHEMISTRY",
                TestCode = "07",
                Price = 200,
                Parameters = new List<TestParameter>()
            };
            var tAlk1 = new TestTemplate
            {
                Id = 9102,
                TestName = "104 SERUM ALKALINE PHOS",
                Department = "CLINICAL BIOCHEMISTRY",
                TestCode = "104",
                Price = 400,
                Parameters = new List<TestParameter>()
            };
            var tBili = new TestTemplate
            {
                Id = 9103,
                TestName = "11 BILIRUBIN TOTAL",
                Department = "CLINICAL BIOCHEMISTRY",
                TestCode = "11",
                Price = 300,
                Parameters = new List<TestParameter>()
            };
            var tAlk2 = new TestTemplate
            {
                Id = 9104,
                TestName = "113 SERUM ALKALINE PHOS",
                Department = "CLINICAL BIOCHEMISTRY",
                TestCode = "113",
                Price = 400,
                Parameters = new List<TestParameter>()
            };

            var tHb = new TestTemplate
            {
                Id = 9001,
                TestName = "HAEMOGLOBIN",
                Department = "HAEMATOLOGY",
                TestCode = "07-HB",
                Price = 300,
                Parameters = new List<TestParameter>()
            };
            var tCross = new TestTemplate
            {
                Id = 9002,
                TestName = "CROSS MATCH / COMPATIBILITY",
                Department = "HAEMATOLOGY",
                TestCode = "CROSS-01",
                Price = 800,
                Parameters = new List<TestParameter>()
            };
            var tEsr = new TestTemplate
            {
                Id = 9003,
                TestName = "ESR (TEST WITH 20-CHAR UNIT)",
                Department = "HAEMATOLOGY",
                TestCode = "34",
                Price = 200,
                Parameters = new List<TestParameter>()
            };
            var tTlc = new TestTemplate
            {
                Id = 9004,
                TestName = "TOTAL LEUCOCYTE COUNT (TLC)",
                Department = "HAEMATOLOGY",
                TestCode = "33",
                Price = 300,
                Parameters = new List<TestParameter>()
            };

            var hba1cTemplate = allTemplates.FirstOrDefault(t => t.TestName.Contains("HBA1C", StringComparison.OrdinalIgnoreCase) || t.TestCode == "109")
                ?? new TestTemplate
                {
                    Id = 9005,
                    TestName = "HbA1C",
                    Department = "SPECIAL CHEMISTRY",
                    TestCode = "109",
                    Price = 800,
                    Parameters = new List<TestParameter>()
                };

            var sampleTemplates = new List<TestTemplate> { tGlu, tAlk1, tBili, tAlk2, tHb, tCross, tEsr, tTlc };

            var sampleSubResults = new List<TestResult>
            {
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = tGlu.Id,
                    ParamName = "7 BLOOD GLUCOSE FASTING",
                    ResultValue = "66",
                    Flag = "Normal",
                    Unit = "mg/dl",
                    NormalRange = "(60-100)"
                },
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = tAlk1.Id,
                    ParamName = "104 SERUM ALKALINE PHOS",
                    ResultValue = "193",
                    Flag = "Normal",
                    Unit = "U/L",
                    NormalRange = "(98-279)"
                },
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = tBili.Id,
                    ParamName = "11 BILIRUBIN TOTAL",
                    ResultValue = "0.4",
                    Flag = "Normal",
                    Unit = "mg/dl",
                    NormalRange = "(0.1-1.1)"
                },
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = tAlk2.Id,
                    ParamName = "113 SERUM ALKALINE PHOS",
                    ResultValue = "191",
                    Flag = "Normal",
                    Unit = "U/L",
                    NormalRange = "CH 98-279"
                },
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = tHb.Id,
                    ParamName = "HAEMOGLOBIN",
                    ResultValue = "70",
                    Flag = "High",
                    Unit = "mm/1st Hrs.",
                    NormalRange = "(F) 11.5-16.5"
                },
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = tCross.Id,
                    ParamName = "CROSS MATCH / COMPATIBILITY",
                    ResultValue = "Non Compatible",
                    Flag = "Non Compatible",
                    Unit = "-",
                    NormalRange = "Compatible"
                },
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = tEsr.Id,
                    ParamName = "ESR (TEST WITH 20-CHAR UNIT)",
                    ResultValue = "25",
                    Flag = "High",
                    Unit = "mm/1st Hrs. (ESR)",
                    NormalRange = "0 - 15"
                },
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = tTlc.Id,
                    ParamName = "TOTAL LEUCOCYTE COUNT (TLC)",
                    ResultValue = "7,500",
                    Flag = "Normal",
                    Unit = "/cumm",
                    NormalRange = "4,000 - 11,000"
                }
            };

            string sampleLetterheadPath = Path.Combine(reportsDir, "PashaLab_Sample_Letterhead_Report.pdf");
            string sampleWithoutLetterheadPath = Path.Combine(reportsDir, "PashaLab_Sample_Without_Letterhead_Report.pdf");

            Console.WriteLine("\n[1/4] Generating PashaLab_Sample_Letterhead_Report.pdf (WITH Letterhead, Adult 45 Y)...");
            pdfService.GenerateMultiTestReportPdf(order, patient, sampleTemplates, sampleSubResults, lab, sampleLetterheadPath, letterheadOnly: false);
            File.Copy(sampleLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_Sample_Letterhead_Report.pdf"), true);
            Console.WriteLine($" -> Saved: {sampleLetterheadPath}");

            Console.WriteLine("\n[2/4] Generating PashaLab_Sample_Without_Letterhead_Report.pdf (WITHOUT Letterhead, Adult 45 Y)...");
            pdfService.GenerateMultiTestReportPdf(order, patient, sampleTemplates, sampleSubResults, lab, sampleWithoutLetterheadPath, letterheadOnly: true);
            File.Copy(sampleWithoutLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_Sample_Without_Letterhead_Report.pdf"), true);
            Console.WriteLine($" -> Saved: {sampleWithoutLetterheadPath}");

            // 7b. Pediatric Demonstration Reports (Years, Months, Days, Hours)
            var infantPatient = new Patient
            {
                Id = 10,
                PatientNo = "1003",
                Name = "BABY OF FATIMA",
                Age = "6M", // 6 Months old
                Gender = "Female",
                Phone = "0300-1234567",
                RelationType = "D/O",
                RelationName = "MUHAMMAD USMAN"
            };
            var infantOrder = new TestOrder
            {
                Id = 1003,
                OrderNo = "ORD202611301003_ped1",
                PatientId = infantPatient.Id,
                SamplingDate = DateTime.Now.ToString("dd/MM/yyyy"),
                ReportDate = DateTime.Now.ToString("dd/MM/yyyy"),
                ReferredBy = "DR. HAMZA TARIQ",
                Status = "Completed",
                Patient = infantPatient
            };
            string infantPath = Path.Combine(reportsDir, "PashaLab_Infant_Age_6M_Report.pdf");
            pdfService.GenerateMultiTestReportPdf(infantOrder, infantPatient, sampleTemplates, sampleSubResults, lab, infantPath, letterheadOnly: false);
            File.Copy(infantPath, Path.Combine(sampleReportsDir, "PashaLab_Infant_Age_6M_Report.pdf"), true);
            Console.WriteLine($" -> Saved: {infantPath}");

            var neonatePatient = new Patient
            {
                Id = 11,
                PatientNo = "1004",
                Name = "BABY OF ZAINAB",
                Age = "15D", // 15 Days old
                Gender = "Male",
                Phone = "0321-7654321",
                RelationType = "S/O",
                RelationName = "AHMAD ALI"
            };
            var neonateOrder = new TestOrder
            {
                Id = 1004,
                OrderNo = "ORD202611301004_ped2",
                PatientId = neonatePatient.Id,
                SamplingDate = DateTime.Now.ToString("dd/MM/yyyy"),
                ReportDate = DateTime.Now.ToString("dd/MM/yyyy"),
                ReferredBy = "DR. NAJAF ALI PASHA",
                Status = "Completed",
                Patient = neonatePatient
            };
            string neonatePath = Path.Combine(reportsDir, "PashaLab_Neonate_Age_15D_Report.pdf");
            pdfService.GenerateMultiTestReportPdf(neonateOrder, neonatePatient, sampleTemplates, sampleSubResults, lab, neonatePath, letterheadOnly: false);
            File.Copy(neonatePath, Path.Combine(sampleReportsDir, "PashaLab_Neonate_Age_15D_Report.pdf"), true);
            Console.WriteLine($" -> Saved: {neonatePath}");

            var newbornPatient = new Patient
            {
                Id = 12,
                PatientNo = "1005",
                Name = "NEWBORN OF AMNA",
                Age = "18H", // 18 Hours old
                Gender = "Female",
                Phone = "0333-9876543",
                RelationType = "D/O",
                RelationName = "BILAL HASSAN"
            };
            var newbornOrder = new TestOrder
            {
                Id = 1005,
                OrderNo = "ORD202611301005_ped3",
                PatientId = newbornPatient.Id,
                SamplingDate = DateTime.Now.ToString("dd/MM/yyyy"),
                ReportDate = DateTime.Now.ToString("dd/MM/yyyy"),
                ReferredBy = "DR. KHAWAR MANSOOR ALI KHAN",
                Status = "Completed",
                Patient = newbornPatient
            };
            string newbornPath = Path.Combine(reportsDir, "PashaLab_Newborn_Age_18H_Report.pdf");
            pdfService.GenerateMultiTestReportPdf(newbornOrder, newbornPatient, sampleTemplates, sampleSubResults, lab, newbornPath, letterheadOnly: false);
            File.Copy(newbornPath, Path.Combine(sampleReportsDir, "PashaLab_Newborn_Age_18H_Report.pdf"), true);
            Console.WriteLine($" -> Saved: {newbornPath}");

            // 7c. Custom Test Builder Demonstration: Parameters starting with Numbers, Alphabets, and Special Characters
            var customBuilderTemplate = new TestTemplate
            {
                Id = 9901,
                TestName = "CUSTOM TEST BUILDER DEMONSTRATION PANEL",
                Department = "CLINICAL BIOCHEMISTRY",
                TestCode = "CUSTOM-01",
                Price = 1500,
                Parameters = new List<TestParameter>()
            };

            var customBuilderResults = new List<TestResult>
            {
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = customBuilderTemplate.Id,
                    ParamName = "HAEMOGLOBIN (ALPHABET START)",
                    ResultValue = "14.2",
                    Flag = "Normal",
                    Unit = "g/dl",
                    NormalRange = "(12.0-16.0)"
                },
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = customBuilderTemplate.Id,
                    ParamName = "24 Hrs. URINE CALCIUM (NUMBER START)",
                    ResultValue = "245",
                    Flag = "High",
                    Unit = "mg/24hr",
                    NormalRange = "(60-200)"
                },
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = customBuilderTemplate.Id,
                    ParamName = "120 Min GLUCOSE (NUMBER START)",
                    ResultValue = "165",
                    Flag = "High",
                    Unit = "mg/dl",
                    NormalRange = "(70-140)"
                },
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = customBuilderTemplate.Id,
                    ParamName = "% ACTIVE MOTILITY (SPECIAL CHAR START)",
                    ResultValue = "68",
                    Flag = "Normal",
                    Unit = "%",
                    NormalRange = "(> 50)"
                },
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = customBuilderTemplate.Id,
                    ParamName = "(AD) ALKALINE PHOS (SPECIAL CHAR START)",
                    ResultValue = "115",
                    Flag = "Normal",
                    Unit = "U/L",
                    NormalRange = "(98-279)"
                },
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = customBuilderTemplate.Id,
                    ParamName = "# TOTAL CELL COUNT (SPECIAL CHAR START)",
                    ResultValue = "6,800",
                    Flag = "Normal",
                    Unit = "/cumm",
                    NormalRange = "(4,000-11,000)"
                },
                new TestResult
                {
                    OrderId = order.Id,
                    TemplateId = customBuilderTemplate.Id,
                    ParamName = "+ / - SCREENING (SPECIAL CHAR START)",
                    ResultValue = "Negative",
                    Flag = "Normal",
                    Unit = "-",
                    NormalRange = "Negative"
                }
            };

            string customBuilderWithLetterhead = Path.Combine(reportsDir, "PashaLab_Custom_Test_Builder_Sample_Report.pdf");
            string customBuilderWithoutLetterhead = Path.Combine(reportsDir, "PashaLab_Custom_Test_Builder_Without_Letterhead_Report.pdf");

            Console.WriteLine("\n[Custom Builder] Generating Custom Test Builder Sample Report (WITH Letterhead)...");
            pdfService.GenerateMultiTestReportPdf(order, patient, new List<TestTemplate> { customBuilderTemplate }, customBuilderResults, lab, customBuilderWithLetterhead, letterheadOnly: false);
            File.Copy(customBuilderWithLetterhead, Path.Combine(sampleReportsDir, "PashaLab_Custom_Test_Builder_Sample_Report.pdf"), true);
            Console.WriteLine($" -> Saved: {customBuilderWithLetterhead}");

            Console.WriteLine("\n[Custom Builder] Generating Custom Test Builder Sample Report (WITHOUT Letterhead)...");
            pdfService.GenerateMultiTestReportPdf(order, patient, new List<TestTemplate> { customBuilderTemplate }, customBuilderResults, lab, customBuilderWithoutLetterhead, letterheadOnly: true);
            File.Copy(customBuilderWithoutLetterhead, Path.Combine(sampleReportsDir, "PashaLab_Custom_Test_Builder_Without_Letterhead_Report.pdf"), true);
            Console.WriteLine($" -> Saved: {customBuilderWithoutLetterhead}");

            // 8. Generate Single Test Report for HbA1c (to verify Department name and chart on single test)
            var singleTemplate = hba1cTemplate ?? sampleTemplates.First();
            var singleResults = allResults.Where(r => r.TemplateId == singleTemplate.Id).ToList();

            string singleWithLetterheadPath = Path.Combine(reportsDir, "PashaLab_Single_Test_Letterhead_Report.pdf");
            string singleWithoutLetterheadPath = Path.Combine(reportsDir, "PashaLab_Single_Test_Without_Letterhead_Report.pdf");

            Console.WriteLine($"\n[3/6] Generating Single Test Report ({singleTemplate.TestName}) WITH Letterhead...");
            pdfService.GenerateTestReportPdf(order, patient, singleTemplate, singleResults, lab, singleWithLetterheadPath, letterheadOnly: false);
            File.Copy(singleWithLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_Single_Test_Letterhead_Report.pdf"), true);
            File.Copy(singleWithLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_HbA1c_Letterhead_Report.pdf"), true);
            File.Copy(singleWithLetterheadPath, Path.Combine(reportsDir, "PashaLab_HbA1c_Letterhead_Report.pdf"), true);
            Console.WriteLine($" -> Saved: {singleWithLetterheadPath}");

            Console.WriteLine($"\n[4/6] Generating Single Test Report ({singleTemplate.TestName}) WITHOUT Letterhead...");
            pdfService.GenerateTestReportPdf(order, patient, singleTemplate, singleResults, lab, singleWithoutLetterheadPath, letterheadOnly: true);
            File.Copy(singleWithoutLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_Single_Test_Without_Letterhead_Report.pdf"), true);
            File.Copy(singleWithoutLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_HbA1c_Without_Letterhead_Report.pdf"), true);
            File.Copy(singleWithoutLetterheadPath, Path.Combine(reportsDir, "PashaLab_HbA1c_Without_Letterhead_Report.pdf"), true);
            Console.WriteLine($" -> Saved: {singleWithoutLetterheadPath}");

            // 8b. Generate Single Test Report for SEMEN ANALYSIS (as requested by user)
            var semenTemplate = allTemplates.FirstOrDefault(t => t.TestName.Contains("SEMEN", StringComparison.OrdinalIgnoreCase) || t.TestCode == "115");
            if (semenTemplate != null)
            {
                var semenResults = allResults.Where(r => r.TemplateId == semenTemplate.Id)
                    .Where(r => !r.ParamName.StartsWith("Head:", StringComparison.OrdinalIgnoreCase) &&
                                !r.ParamName.StartsWith("Mid-Piece:", StringComparison.OrdinalIgnoreCase) &&
                                !r.ParamName.StartsWith("Tail:", StringComparison.OrdinalIgnoreCase) &&
                                !r.ParamName.Equals("Viscosity", StringComparison.OrdinalIgnoreCase) &&
                                !r.ParamName.Equals("Reaction", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                Console.WriteLine($"Found Semen Template: '{semenTemplate.TestName}' (Code: {semenTemplate.TestCode}) with {semenResults.Count} core clinical parameters.");

                // Set realistic and comprehensive clinical values for semen parameters
                foreach (var sr in semenResults)
                {
                    string pName = sr.ParamName.ToUpper();
                    if (pName.Contains("TYPE")) { sr.ResultValue = "MANUAL"; sr.NormalRange = "Manual"; sr.Flag = "Normal"; sr.Unit = "-"; }
                    else if (pName.Contains("PLACE")) { sr.ResultValue = "LAB"; sr.NormalRange = "Lab / Home"; sr.Flag = "Normal"; sr.Unit = "-"; }
                    else if (pName.Contains("BROUGHT")) { sr.ResultValue = "SELF"; sr.NormalRange = "Self"; sr.Flag = "Normal"; sr.Unit = "-"; }
                    else if (pName.Contains("ABSTINENCE")) { sr.ResultValue = "3"; sr.Unit = "Days"; sr.NormalRange = "3 - 5"; sr.Flag = "Normal"; }
                    else if (pName.Contains("QUANTITY") || pName.Contains("VOLUME")) { sr.ResultValue = "2.8"; sr.Unit = "ml"; sr.NormalRange = "1.5 - 5.0"; sr.Flag = "Normal"; }
                    else if (pName.Contains("COLOUR") || pName.Contains("COLOR")) { sr.ResultValue = "Creamy White"; sr.NormalRange = "Creamy White"; sr.Flag = "Normal"; sr.Unit = "-"; }
                    else if (pName.Contains("CONSISTENCY")) { sr.ParamName = "Consistency / Viscosity"; sr.ResultValue = "Normal / Thin"; sr.NormalRange = "Normal / Thin"; sr.Flag = "Normal"; sr.Unit = "-"; }
                    else if (pName.Equals("PH") || pName.Contains("PH")) { sr.ParamName = "Reaction / pH"; sr.ResultValue = "7.6 (Alkaline)"; sr.NormalRange = "7.2 - 8.0"; sr.Flag = "Normal"; sr.Unit = "-"; }
                    else if (pName.Contains("ODOUR")) { sr.ResultValue = "Specific"; sr.NormalRange = "Specific"; sr.Flag = "Normal"; sr.Unit = "-"; }
                    else if (pName.Contains("LIQUEFACTION")) { sr.ResultValue = "Complete in 25 mins"; sr.NormalRange = "Within 30-60 mins"; sr.Flag = "Normal"; sr.Unit = "-"; }
                    else if (pName.Contains("TOTAL SPERM COUNT") || (pName.Contains("COUNT") && !pName.Contains("PUS"))) { sr.ResultValue = "68"; sr.Unit = "million/ml"; sr.NormalRange = "40 - 100"; sr.Flag = "Normal"; }
                    else if (pName.Contains("ACTIVE")) { sr.ResultValue = "65"; sr.Unit = "%"; sr.NormalRange = "> 50"; sr.Flag = "Normal"; }
                    else if (pName.Contains("SLUGGISH")) { sr.ResultValue = "15"; sr.Unit = "%"; sr.NormalRange = "< 20"; sr.Flag = "Normal"; }
                    else if (pName.Contains("NON-MOTILE") || pName.Contains("DEAD")) { sr.ResultValue = "20"; sr.Unit = "%"; sr.NormalRange = "< 25"; sr.Flag = "Normal"; }
                    else if (pName.Contains("NORMAL FORMS") || pName.Contains("NORMAL MORPHOLOGY")) { sr.ResultValue = "78"; sr.Unit = "%"; sr.NormalRange = "> 70"; sr.Flag = "Normal"; }
                    else if (pName.Contains("ABNORMAL FORMS") || pName.Contains("ABNORMAL MORPHOLOGY")) { sr.ResultValue = "22"; sr.Unit = "%"; sr.NormalRange = "< 30"; sr.Flag = "Normal"; }
                    else if (pName.Contains("PUS") || pName.Contains("WBC")) { sr.ResultValue = "2-4"; sr.Unit = "/HPF"; sr.NormalRange = "0 - 4"; sr.Flag = "Normal"; }
                    else if (pName.Contains("R.B.C") || pName.Contains("RBC")) { sr.ResultValue = "Nil"; sr.Unit = "/HPF"; sr.NormalRange = "Nil"; sr.Flag = "Normal"; }
                    else if (pName.Contains("EPITHELIAL")) { sr.ResultValue = "Nil"; sr.Unit = "/HPF"; sr.NormalRange = "Nil"; sr.Flag = "Normal"; }
                    else if (pName.Contains("OTHERS") || pName.Contains("DEBRIS")) { sr.ResultValue = "Nil"; sr.NormalRange = "Nil"; sr.Flag = "Normal"; sr.Unit = "-"; }
                    else if (pName.Contains("CONCLUSION")) { sr.ResultValue = "Normozoospermia"; sr.NormalRange = "Normozoospermia"; sr.Flag = "Normal"; sr.Unit = "-"; }
                }

                var semenOrder = new TestOrder
                {
                    Id = 2,
                    OrderNo = "ORD-20261117-0115",
                    TrId = "TR-115",
                    TrNo = "TR-115",
                    PatientId = patient.Id,
                    SamplingDate = DateTime.Now.ToString("dd/MM/yyyy"),
                    ReportDate = DateTime.Now.ToString("dd/MM/yyyy"),
                    CollectionTime = "10:30 AM",
                    ReportingTime = "12:00 PM",
                    RegisteredAt = "Main Lab",
                    CreatedAt = DateTime.Now,
                    ReferredBy = "Dr. Najaf Ali Pasha",
                    Remarks = "Semen analysis performed strictly according to WHO 6th edition laboratory manual criteria. Normal sperm concentration, progressive motility, and morphology observed (Normozoospermia). Correlate clinically with reproductive history.",
                    Subtotal = 1200,
                    Discount = 0,
                    NetTotal = 1200,
                    PaidAmount = 1200,
                    BalanceDue = 0,
                    Status = "Completed",
                    Patient = patient
                };

                string semenWithLetterheadPath = Path.Combine(reportsDir, "PashaLab_Semen_Test_Letterhead_Report.pdf");
                string semenWithoutLetterheadPath = Path.Combine(reportsDir, "PashaLab_Semen_Test_Without_Letterhead_Report.pdf");

                Console.WriteLine($"\n[Semen 1/2] Generating Single Test Report (SEMEN ANALYSIS) WITH Letterhead...");
                pdfService.GenerateTestReportPdf(semenOrder, patient, semenTemplate, semenResults, lab, semenWithLetterheadPath, letterheadOnly: false);
                File.Copy(semenWithLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_Semen_Test_Letterhead_Report.pdf"), true);
                Console.WriteLine($" -> Saved: {semenWithLetterheadPath}");

                Console.WriteLine($"\n[Semen 2/2] Generating Single Test Report (SEMEN ANALYSIS) WITHOUT Letterhead...");
                pdfService.GenerateTestReportPdf(semenOrder, patient, semenTemplate, semenResults, lab, semenWithoutLetterheadPath, letterheadOnly: true);
                File.Copy(semenWithoutLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_Semen_Test_Without_Letterhead_Report.pdf"), true);
                Console.WriteLine($" -> Saved: {semenWithoutLetterheadPath}");
            }

            // =========================================================================
            // SAMPLE_REPORT_03: ZERO-MARGIN FULL-PAGE STRETCHED SAMPLES (8.25x11.5 & A4)
            // =========================================================================
            string dir03 = Path.Combine(reportsDir, "sample_report_03");
            if (Directory.Exists(dir03))
            {
                foreach (var oldPdf in Directory.GetFiles(dir03))
                    File.Delete(oldPdf);
            }
            Directory.CreateDirectory(dir03);
            var receipt03Order = new TestOrder
            {
                Id = 1,
                OrderNo = "ORD20261121125602094_932c",
                PatientId = patient.Id,
                SamplingDate = "21/11/2026",
                ReportDate = "21/11/2026",
                ReferredBy = "DR. KHAWAR MANSOOR ALI KHAN",
                Subtotal = sampleTemplates.Sum(t => t.Price > 0 ? t.Price : 800),
                Discount = 0,
                NetTotal = sampleTemplates.Sum(t => t.Price > 0 ? t.Price : 800),
                PaidAmount = sampleTemplates.Sum(t => t.Price > 0 ? t.Price : 800),
                BalanceDue = 0,
                Status = "Completed",
                Patient = patient
            };
            Console.WriteLine("\n[Sample Report 03] Generating 8.25\"x11.5\" & A4 Full-Page Centered-Dept Samples...");

            pdfService.GenerateMultiTestReportPdf(order, patient, sampleTemplates, sampleSubResults, lab,
                Path.Combine(dir03, "FullPage_8.25x11.5_Sample_Letterhead_Report.pdf"), letterheadOnly: false, fullPageZeroMargin: true, useClient85x115: true);

            pdfService.GenerateMultiTestReportPdf(order, patient, sampleTemplates, sampleSubResults, lab,
                Path.Combine(dir03, "FullPage_8.25x11.5_Sample_Without_Letterhead_Report.pdf"), letterheadOnly: true, fullPageZeroMargin: true, useClient85x115: true);

            pdfService.GenerateMultiTestReportPdf(order, patient, sampleTemplates, sampleSubResults, lab,
                Path.Combine(dir03, "FullPage_A4_Sample_Letterhead_Report.pdf"), letterheadOnly: false, fullPageZeroMargin: true, useClient85x115: false);

            pdfService.GenerateMultiTestReportPdf(order, patient, new List<TestTemplate> { customBuilderTemplate }, customBuilderResults, lab,
                Path.Combine(dir03, "FullPage_8.25x11.5_Custom_Builder_Letterhead_Report.pdf"), letterheadOnly: false, fullPageZeroMargin: true, useClient85x115: true);

            pdfService.GenerateMultiTestReportPdf(order, patient, new List<TestTemplate> { customBuilderTemplate }, customBuilderResults, lab,
                Path.Combine(dir03, "FullPage_8.25x11.5_Custom_Builder_Without_Letterhead_Report.pdf"), letterheadOnly: true, fullPageZeroMargin: true, useClient85x115: true);

            pdfService.GenerateMultiTestReportPdf(order, patient, new List<TestTemplate> { singleTemplate }, singleResults, lab,
                Path.Combine(dir03, "FullPage_8.25x11.5_HbA1c_Single_Test_Letterhead_Report.pdf"), letterheadOnly: false, fullPageZeroMargin: true, useClient85x115: true);

            pdfService.GenerateMultiTestReportPdf(order, patient, new List<TestTemplate> { singleTemplate }, singleResults, lab,
                Path.Combine(dir03, "FullPage_8.25x11.5_HbA1c_Single_Test_Without_Letterhead_Report.pdf"), letterheadOnly: true, fullPageZeroMargin: true, useClient85x115: true);

            pdfService.GenerateMultiTestReceiptPdf(receipt03Order, patient, sampleTemplates, lab,
                Path.Combine(dir03, "FullPage_8.25x11.5_Sample_Letterhead_Receipt.pdf"), letterheadOnly: false, fullPageZeroMargin: true, useClient85x115: true);

            pdfService.GenerateMultiTestReceiptPdf(receipt03Order, patient, sampleTemplates, lab,
                Path.Combine(dir03, "FullPage_8.25x11.5_Sample_Without_Letterhead_Receipt.pdf"), letterheadOnly: true, fullPageZeroMargin: true, useClient85x115: true);

            // Also include Long-Name Single-Line Stress Test in 8.25" x 11.5" inside sample_report_03
            var stressPatient03 = new Patient
            {
                Id = 999,
                PatientNo = "PID-2026-CHIN-100294-EXTREME99",
                Name = "HAFIZ MUHAMMAD ABDULLAH KHAN QADRI",
                Age = "45 Y",
                Gender = "Male",
                Phone = "0300-1234567 / 0321-7654321",
                RelationType = "S/O",
                RelationName = "CHAUDHRY MUHAMMAD SULEMAN SHAHID KHAN"
            };
            var stressOrder03 = new TestOrder
            {
                Id = 999,
                OrderNo = "ORD20261201145055094_LONG_TEST_999",
                PatientId = stressPatient03.Id,
                SamplingDate = "01/12/2026 10:30 AM",
                ReportDate = "01/12/2026 05:45 PM",
                ReferredBy = "DR. KHAWAR MANSOOR ALI KHAN NIAZI",
                Status = "Completed",
                Remarks = "Short remarks fit large.",
                Patient = stressPatient03
            };
            pdfService.GenerateMultiTestReportPdf(stressOrder03, stressPatient03, sampleTemplates, sampleSubResults, lab,
                Path.Combine(dir03, "FullPage_8.25x11.5_Long_Text_Dynamic_Fit_Report.pdf"), letterheadOnly: false, fullPageZeroMargin: true, useClient85x115: true);

            Console.WriteLine($" -> Saved all 10 8.25\"x11.5\" & A4 PDFs to: {dir03}");
            if (only03)
            {
                Console.WriteLine("\n[--only-03] Finished sample_report_03 generation!");
                return;
            }

            // 9. Generate Complete ALL TESTS Report (all 108 tests with random values)
            string allTestsLetterheadPath = Path.Combine(reportsDir, "PashaLab_All_Tests_Letterhead_Report.pdf");
            string allTestsWithoutLetterheadPath = Path.Combine(reportsDir, "PashaLab_All_Tests_Without_Letterhead_Report.pdf");

            double allTestsSubtotal = allTemplates.Sum(t => t.Price > 0 ? t.Price : 500);
            var allTestsOrder = new TestOrder
            {
                Id = 1002,
                OrderNo = "ORD20261121125602094_932c",
                TrId = "TR-1002",
                TrNo = "TR-1002",
                PatientId = patient.Id,
                SamplingDate = "21/11/2026",
                ReportDate = "21/11/2026",
                CollectionTime = "10:30 AM",
                ReportingTime = "01:30 PM",
                RegisteredAt = "Main Lab",
                CreatedAt = DateTime.Now,
                ReferredBy = "DR. KHAWAR MANSOOR ALI KHAN",
                Remarks = "All laboratory investigation findings must be correlated clinically with patient history, physical examination, and concurrent therapeutic regimens. Biological variations may occur secondary to dietary factors, medications, or physical exertion.",
                Subtotal = allTestsSubtotal,
                Discount = 0,
                NetTotal = allTestsSubtotal,
                PaidAmount = allTestsSubtotal,
                BalanceDue = 0,
                Status = "Completed",
                Patient = patient
            };

            Console.WriteLine("\n[5/10] Generating PashaLab_All_Tests_Letterhead_Report.pdf (ALL 108 TESTS WITH Letterhead)...");
            pdfService.GenerateMultiTestReportPdf(allTestsOrder, patient, allTemplates, allResults, lab, allTestsLetterheadPath, letterheadOnly: false);
            File.Copy(allTestsLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_All_Tests_Letterhead_Report.pdf"), true);
            Console.WriteLine($" -> Saved: {allTestsLetterheadPath}");

            Console.WriteLine("\n[6/10] Generating PashaLab_All_Tests_Without_Letterhead_Report.pdf (ALL 108 TESTS WITHOUT Letterhead)...");
            pdfService.GenerateMultiTestReportPdf(allTestsOrder, patient, allTemplates, allResults, lab, allTestsWithoutLetterheadPath, letterheadOnly: true);
            File.Copy(allTestsWithoutLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_All_Tests_Without_Letterhead_Report.pdf"), true);
            Console.WriteLine($" -> Saved: {allTestsWithoutLetterheadPath}");

            // 10. Generate Receipts (All Tests and Sample Tests, both With and Without Letterhead)
            string allReceiptLetterheadPath = Path.Combine(reportsDir, "PashaLab_All_Tests_Letterhead_Receipt.pdf");
            string allReceiptWithoutLetterheadPath = Path.Combine(reportsDir, "PashaLab_All_Tests_Without_Letterhead_Receipt.pdf");

            Console.WriteLine("\n[7/10] Generating PashaLab_All_Tests_Letterhead_Receipt.pdf (ALL TESTS RECEIPT WITH Letterhead)...");
            pdfService.GenerateMultiTestReceiptPdf(allTestsOrder, patient, allTemplates, lab, allReceiptLetterheadPath, letterheadOnly: false);
            File.Copy(allReceiptLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_All_Tests_Letterhead_Receipt.pdf"), true);
            Console.WriteLine($" -> Saved: {allReceiptLetterheadPath}");

            Console.WriteLine("\n[8/10] Generating PashaLab_All_Tests_Without_Letterhead_Receipt.pdf (ALL TESTS RECEIPT WITHOUT Letterhead)...");
            pdfService.GenerateMultiTestReceiptPdf(allTestsOrder, patient, allTemplates, lab, allReceiptWithoutLetterheadPath, letterheadOnly: true);
            File.Copy(allReceiptWithoutLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_All_Tests_Without_Letterhead_Receipt.pdf"), true);
            Console.WriteLine($" -> Saved: {allReceiptWithoutLetterheadPath}");

            var sampleReceiptOrder = new TestOrder
            {
                Id = 1,
                OrderNo = "ORD-20261112-0042",
                PatientId = patient.Id,
                SamplingDate = DateTime.Now.ToString("dd/MM/yyyy"),
                ReportDate = DateTime.Now.ToString("dd/MM/yyyy"),
                ReferredBy = "Dr. Najaf Ali Pasha",
                Subtotal = sampleTemplates.Sum(t => t.Price > 0 ? t.Price : 800),
                Discount = 0,
                NetTotal = sampleTemplates.Sum(t => t.Price > 0 ? t.Price : 800),
                PaidAmount = sampleTemplates.Sum(t => t.Price > 0 ? t.Price : 800),
                BalanceDue = 0,
                Status = "Completed",
                Patient = patient
            };

            string sampleReceiptLetterheadPath = Path.Combine(reportsDir, "PashaLab_Sample_Letterhead_Receipt.pdf");
            string sampleReceiptWithoutLetterheadPath = Path.Combine(reportsDir, "PashaLab_Sample_Without_Letterhead_Receipt.pdf");

            Console.WriteLine("\n[9/10] Generating PashaLab_Sample_Letterhead_Receipt.pdf (SAMPLE RECEIPT WITH Letterhead)...");
            pdfService.GenerateMultiTestReceiptPdf(sampleReceiptOrder, patient, sampleTemplates, lab, sampleReceiptLetterheadPath, letterheadOnly: false);
            File.Copy(sampleReceiptLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_Sample_Letterhead_Receipt.pdf"), true);
            Console.WriteLine($" -> Saved: {sampleReceiptLetterheadPath}");

            Console.WriteLine("\n[10/10] Generating PashaLab_Sample_Without_Letterhead_Receipt.pdf (SAMPLE RECEIPT WITHOUT Letterhead)...");
            pdfService.GenerateMultiTestReceiptPdf(sampleReceiptOrder, patient, sampleTemplates, lab, sampleReceiptWithoutLetterheadPath, letterheadOnly: true);
            File.Copy(sampleReceiptWithoutLetterheadPath, Path.Combine(sampleReportsDir, "PashaLab_Sample_Without_Letterhead_Receipt.pdf"), true);
            Console.WriteLine($" -> Saved: {sampleReceiptWithoutLetterheadPath}");

            // 11. Extreme Long Names Single-Line Stress Test (Report & Receipt)
            var longPatient = new Patient
            {
                Id = 999,
                PatientNo = "PID-2026-CHIN-100294-EXTREME99",
                Name = "HAFIZ MUHAMMAD ABDULLAH KHAN QADRI",
                Age = "45 Y",
                Gender = "Male",
                Phone = "0300-1234567 / 0321-7654321",
                RelationType = "S/O",
                RelationName = "CHAUDHRY MUHAMMAD SULEMAN SHAHID KHAN"
            };
            var longOrder = new TestOrder
            {
                Id = 999,
                OrderNo = "ORD20261201145055094_LONG_TEST_999",
                PatientId = longPatient.Id,
                SamplingDate = "01/12/2026 10:30 AM",
                ReportDate = "01/12/2026 05:45 PM",
                ReferredBy = "DR. KHAWAR MANSOOR ALI KHAN NIAZI",
                Status = "Completed",
                Subtotal = 2900,
                Discount = 200,
                NetTotal = 2700,
                PaidAmount = 2700,
                BalanceDue = 0,
                CreatedBy = "Senior Lab Reception Operator Chiniot",
                Patient = longPatient
            };
            string longReportPath = Path.Combine(reportsDir, "PashaLab_Long_Names_Single_Line_Report.pdf");
            string longReceiptPath = Path.Combine(reportsDir, "PashaLab_Long_Names_Single_Line_Receipt.pdf");
            pdfService.GenerateMultiTestReportPdf(longOrder, longPatient, sampleTemplates, sampleSubResults, lab, longReportPath, letterheadOnly: false);
            pdfService.GenerateMultiTestReceiptPdf(longOrder, longPatient, sampleTemplates, lab, longReceiptPath, letterheadOnly: false);
            Console.WriteLine($" -> Saved Stress Tests: {longReportPath} & {longReceiptPath}");

            Console.WriteLine("\n=================================================");
            Console.WriteLine("  ALL SAMPLE REPORTS & RECEIPTS GENERATED!      ");
            Console.WriteLine("=================================================");
        }

        private static string GetTailoredAdvice(TestTemplate template, ref int index)
        {
            string tName = (template.TestName ?? "").ToUpper();
            string dept = (template.Department ?? "").ToUpper();

            if (tName.Contains("CBC") || tName.Contains("COMPLETE BLOOD") || tName.Contains("HAEMOGRAM") || tName.Contains("HAEMOGLOBIN"))
            {
                return "Red cell indices and differential leukocyte counts show physiological distribution. Recommend peripheral blood smear examination if acute clinical symptoms persist.";
            }
            if (tName.Contains("HBA1C") || template.TestCode == "109")
            {
                return "Glycated haemoglobin level reflects average glycemic control over preceding 8-12 weeks. Clinical correlation with regular fasting blood glucose monitoring advised.";
            }
            if (tName.Contains("SEMEN") || template.TestCode == "115")
            {
                return "Semen analysis performed strictly as per WHO 6th Edition criteria. Sample collected following 3 days abstinence. Repeat analysis advised after 3-4 weeks to evaluate biological variation.";
            }
            if (tName.Contains("URINE") || template.TestCode == "114" || template.TestCode == "120")
            {
                return "Physico-chemical and microscopic examination complete. Advise adequate fluid intake and microbiological culture if lower urinary tract infection symptoms are clinically suspected.";
            }
            if (tName.Contains("CROSS MATCH") || tName.Contains("BLOOD GROUP"))
            {
                return "Major and minor cross-match performed at 37°C using AHG Coombs phase. Units are fully compatible. Strict bedside identification mandatory prior to transfusion.";
            }
            if (tName.Contains("LIPID") || tName.Contains("CHOLESTEROL") || tName.Contains("TRIGLYCERIDE"))
            {
                return "Lipid profile parameters should be interpreted alongside total cardiovascular risk profile, BMI, and lifestyle factors. Low saturated fat diet and exercise counseling recommended.";
            }
            if (tName.Contains("LFT") || tName.Contains("LIVER") || tName.Contains("BILIRUBIN") || tName.Contains("ALT") || tName.Contains("AST"))
            {
                return "Hepatic clearance and transaminase values reflect active hepatocellular integrity. Periodic monitoring recommended if hepatotoxic medications are administered.";
            }
            if (tName.Contains("RFT") || tName.Contains("RENAL") || tName.Contains("UREA") || tName.Contains("CREATININE"))
            {
                return "Renal excretory markers are within expected clinical range. Adequate daily hydration advised; correlate with blood pressure and urinalysis findings.";
            }
            if (tName.Contains("THYROID") || tName.Contains("TSH") || tName.Contains("T3") || tName.Contains("T4"))
            {
                return "Thyroid hormonal indices are consistent with euthyroid physiological status. Clinical correlation with clinical metabolic features is advised.";
            }
            if (tName.Contains("HCV") || tName.Contains("HBSAG") || tName.Contains("HIV") || tName.Contains("VDRL") || tName.Contains("TYPH"))
            {
                return "Immuno-chromatographic / ELISA screening evaluated against calibrated negative and positive controls. Correlate with presenting signs and exposure history.";
            }

            // Fallback to rotating generic realistic advice
            string advice = GenericClinicalAdvices[index % GenericClinicalAdvices.Length];
            index++;
            return advice;
        }

        private static string GenerateRandomValue(TestTemplate template, TestParameter param)
        {
            string pName = (param.ParamName ?? "").Trim();
            string pLower = pName.ToLower();
            string range = (param.NormalRange ?? "").Trim();
            string rangeLower = range.ToLower();

            // Donor / Recipient Fields
            if (pLower == "donor name") return "Mr. Hamza Tariq";
            if (pLower == "donor cnic") return "35401-4567891-3";
            if (pLower == "donor contact number") return "0301-7654321";
            if (pLower == "donor blood group") return "B";
            if (pLower == "donor rh factor") return "Positive";
            if (pLower == "recipient name") return "Mr. Muhammad Usman Khan";
            if (pLower == "patient blood group") return "B";
            if (pLower == "patient rh factor") return "Positive";
            if (pLower == "compatibility" || pLower.Contains("compatibility")) return "Compatible";

            // Blood Group test
            if (pLower == "blood group" || template.TestCode == "10")
            {
                string[] groups = { "B Positive", "O Positive", "A Positive", "AB Positive" };
                return groups[Rnd.Next(groups.Length)];
            }
            if (pLower == "rh factor") return "Positive";

            // Qualitative negative / normal fields
            if (rangeLower.Contains("negative") || rangeLower.Contains("non-reactive") || rangeLower.Contains("nil") || rangeLower.Contains("absent"))
            {
                // 92% normal/negative, 8% positive/trace
                if (Rnd.Next(100) < 92)
                {
                    if (rangeLower.Contains("negative")) return "Negative";
                    if (rangeLower.Contains("non-reactive")) return "Non-Reactive";
                    if (rangeLower.Contains("nil")) return "Nil";
                    if (rangeLower.Contains("absent")) return "Absent";
                    return "Negative";
                }
                else
                {
                    if (rangeLower.Contains("negative")) return "Positive";
                    if (rangeLower.Contains("non-reactive")) return "Reactive";
                    if (rangeLower.Contains("nil")) return "Trace (+)";
                    if (rangeLower.Contains("absent")) return "Present (+)";
                    return "Positive";
                }
            }

            // Urine / Stool physical parameters
            if (pLower.Contains("color") || pLower.Contains("colour"))
            {
                string[] colors = { "Pale Yellow", "Light Amber", "Straw", "Yellow" };
                return colors[Rnd.Next(colors.Length)];
            }
            if (pLower.Contains("appearance") || pLower.Contains("transparency") || pLower.Contains("clarity"))
            {
                return Rnd.Next(100) < 85 ? "Clear" : "Slightly Hazy";
            }
            if (pLower.Contains("consistency"))
            {
                return "Formed";
            }
            if (pLower.Contains("specific gravity"))
            {
                return (1.015 + (Rnd.Next(0, 15) * 0.001)).ToString("0.000", CultureInfo.InvariantCulture);
            }
            if (pLower.Contains("reaction") || pLower == "ph")
            {
                return (5.5 + (Rnd.Next(0, 20) * 0.1)).ToString("0.0", CultureInfo.InvariantCulture);
            }
            if (pLower.Contains("liquefaction"))
            {
                return "Complete in 25 mins";
            }
            if (pLower.Contains("viscosity"))
            {
                return "Normal";
            }
            if (pLower.Contains("motility") || pLower.Contains("rapid linear") || pLower.Contains("active"))
            {
                return $"{Rnd.Next(55, 75)}";
            }

            // Numeric min-max range
            double min = param.MinVal;
            double max = param.MaxVal;

            if (min == 0 && max == 0 && !string.IsNullOrWhiteSpace(range))
            {
                var match = Regex.Match(range, @"([\d\.]+)\s*-\s*([\d\.]+)");
                if (match.Success)
                {
                    double.TryParse(match.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out min);
                    double.TryParse(match.Groups[2].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out max);
                }
                else
                {
                    var ltMatch = Regex.Match(range, @"<\s*([\d\.]+)");
                    if (ltMatch.Success)
                    {
                        double.TryParse(ltMatch.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out max);
                        min = max * 0.3;
                    }
                    else
                    {
                        var gtMatch = Regex.Match(range, @">\s*([\d\.]+)");
                        if (gtMatch.Success)
                        {
                            double.TryParse(gtMatch.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out min);
                            max = min * 2.0;
                        }
                    }
                }
            }

            if (max > min && max > 0)
            {
                bool hasDecimals = (min % 1 != 0) || (max % 1 != 0) || (max < 15);
                int dice = Rnd.Next(100);

                double val;
                if (dice < 75) // 75% within normal range
                {
                    val = min + (Rnd.NextDouble() * (max - min));
                }
                else if (dice < 88) // 13% slightly elevated
                {
                    val = max + (Rnd.NextDouble() * (max - min) * 0.25);
                }
                else // 12% slightly lower
                {
                    val = Math.Max(0.1, min - (Rnd.NextDouble() * (max - min) * 0.20));
                }

                if (hasDecimals)
                {
                    return val.ToString("0.0", CultureInfo.InvariantCulture);
                }
                else
                {
                    return Math.Round(val).ToString("0", CultureInfo.InvariantCulture);
                }
            }

            // Fallback to default val or clean fallback
            if (!string.IsNullOrWhiteSpace(param.DefaultVal))
            {
                return param.DefaultVal;
            }

            return "Normal";
        }
    }
}
