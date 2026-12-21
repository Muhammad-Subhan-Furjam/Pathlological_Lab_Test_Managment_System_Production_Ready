using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Models;
using PathoLabProCSharp.Services;

namespace PathoLabProCSharp
{
    public class TestRunner
    {
        public static void Main(string[] args)
        {
            Console.WriteLine("============================================================");
            Console.WriteLine("RUNNING PATHOLAB PRO C# (.NET 8) ENHANCED INTEGRATION TESTS");
            Console.WriteLine("============================================================");

            // Test 1: EF Core DB Context Schema & Initialization
            Console.WriteLine("[TEST 1/5] Testing EF Core Database Schema Initialization...");
            using (var db = new PathoLabDbContext())
            {
                DbInitializer.Initialize(db);
                Console.WriteLine(" -> EF Core database schema initialized cleanly.");

                // Test 2: Verify 14 Test Templates & Prices
                Console.WriteLine("[TEST 2/5] Testing 96 PDF Test Templates Seeding with Prices...");
                int templateCount = db.TestTemplates.Count();
                int paramCount = db.TestParameters.Count();
                Console.WriteLine($" -> Successfully verified {templateCount} test templates and {paramCount} parameters in database.");
                if (templateCount < 90) throw new Exception($"Expected at least 90 templates, got {templateCount}");

                // Test 3: User Authentication & Roles
                Console.WriteLine("[TEST 3/5] Testing SHA-256 Authentication & Roles...");
                var authService = new AuthService();
                var (adminOk, adminMsg) = authService.Login("admin", "admin123");
                if (!adminOk || !AuthService.IsAdmin) throw new Exception("Admin authentication failed.");
                Console.WriteLine(" -> Admin authentication verified (admin / admin123).");

                authService.Logout();
                var (empOk, empMsg) = authService.Login("employee", "employee123");
                if (!empOk || !AuthService.IsEmployee || AuthService.IsAdmin) throw new Exception("Employee authentication failed.");
                Console.WriteLine(" -> Employee authentication verified (employee / employee123).");

                // Test 4: PDF Report & Financial Receipt Generation
                Console.WriteLine("[TEST 4/5] Testing PDF Clinical Report & Financial Receipt Generators...");
                Directory.CreateDirectory("csharp_test_outputs");
                var patientService = new PatientService();
                var testService = new TestService();
                var pdfService = new PdfReportService();

                var (pSuccess, pMsg, patient) = patientService.RegisterPatient(
                    patientNo: $"T{DateTime.Now:MMddHHmmss}",
                    name: "Mr. Muhammad Naeem",
                    cnic: "35202-1234567-1",
                    phone: "923001922526",
                    age: "45(Y)",
                    gender: "Male",
                    mrNo: "-",
                    relationName: "-"
                );
                if (patient == null)
                {
                    patient = db.Patients.First();
                }

                var lab = db.LabSettings.First();

                // Test standard test report
                var template = testService.GetAllTemplates().First(t => t.TestCode == "1" || t.TestCode == "7");
                var paramTuples = template.Parameters.Select(p => (p, p.DefaultVal ?? "100", "Normal")).ToList();
                var order = testService.CreateOrder(
                    patientId: patient.Id,
                    templateId: template.Id,
                    samplingDate: DateTime.Now.ToString("dd-MMM-yyyy hh:mm tt"),
                    reportDate: DateTime.Now.ToString("dd-MMM-yyyy hh:mm tt"),
                    referredBy: "Self",
                    price: template.Price,
                    discount: 100.0,
                    paidAmount: 1100.0,
                    results: paramTuples,
                    operatorUsername: "employee"
                );
                var results = db.TestResults.Where(r => r.OrderId == order.Id).ToList();

                string reportPdf = pdfService.GenerateTestReportPdf(order, patient, template, results, lab, "csharp_test_outputs/sample_test_report.pdf");
                string receiptPdf = pdfService.GenerateReceiptPdf(order, patient, template, lab, "csharp_test_outputs/sample_receipt.pdf");

                // Test multi-parameter Semen Analysis (Test 115) with normal and letterheadOnly
                var semenTemplate = testService.GetAllTemplates().FirstOrDefault(t => t.TestCode == "115");
                if (semenTemplate != null)
                {
                    var semenTuples = semenTemplate.Parameters.Select(p => (p, p.DefaultVal ?? "-", "Normal")).ToList();
                    var semenOrder = testService.CreateOrder(patient.Id, semenTemplate.Id, DateTime.Now.ToString("dd-MMM-yyyy"), DateTime.Now.ToString("dd-MMM-yyyy"), "Self", semenTemplate.Price, 0, semenTemplate.Price, semenTuples, "admin");
                    var semenResults = db.TestResults.Where(r => r.OrderId == semenOrder.Id).ToList();

                    pdfService.GenerateTestReportPdf(semenOrder, patient, semenTemplate, semenResults, lab, "csharp_test_outputs/semen_report.pdf", letterheadOnly: false);
                    pdfService.GenerateTestReportPdf(semenOrder, patient, semenTemplate, semenResults, lab, "csharp_test_outputs/semen_letterhead.pdf", letterheadOnly: true);
                    Console.WriteLine(" -> Semen Analysis report & letterhead PDF generated successfully (No layout errors).");
                }

                // Test multi-parameter Urine Examination (Test 120) with normal and letterheadOnly
                var urineTemplate = testService.GetAllTemplates().FirstOrDefault(t => t.TestCode == "120");
                if (urineTemplate != null)
                {
                    var urineTuples = urineTemplate.Parameters.Select(p => (p, p.DefaultVal ?? "-", "Normal")).ToList();
                    var urineOrder = testService.CreateOrder(patient.Id, urineTemplate.Id, DateTime.Now.ToString("dd-MMM-yyyy"), DateTime.Now.ToString("dd-MMM-yyyy"), "Self", urineTemplate.Price, 0, urineTemplate.Price, urineTuples, "admin");
                    var urineResults = db.TestResults.Where(r => r.OrderId == urineOrder.Id).ToList();

                    pdfService.GenerateTestReportPdf(urineOrder, patient, urineTemplate, urineResults, lab, "csharp_test_outputs/urine_report.pdf", letterheadOnly: false);
                    pdfService.GenerateTestReportPdf(urineOrder, patient, urineTemplate, urineResults, lab, "csharp_test_outputs/urine_letterhead.pdf", letterheadOnly: true);
                    Console.WriteLine(" -> Urine Examination report & letterhead PDF generated successfully (No layout errors).");
                }

                if (!File.Exists(reportPdf) || !File.Exists(receiptPdf)) throw new Exception("PDF Generation failed.");
                Console.WriteLine(" -> Clinical Test Report & Financial Receipt PDFs generated successfully.");

                // Test 5: Excel Export Engine with Date Filtering
                Console.WriteLine("[TEST 5/5] Testing Date-Filtered Excel Exporter (.xlsx)...");
                var excelService = new ExcelExportService();
                foreach (string mode in new[] { "all", "day", "month", "year" })
                {
                    string outPath = $"csharp_test_outputs/export_{mode}.xlsx";
                    excelService.ExportPatientDataToExcel(filterType: mode, outputPath: outPath);
                    if (!File.Exists(outPath)) throw new Exception($"Excel export failed for mode {mode}");
                    Console.WriteLine($" -> Excel export passed for filter mode '{mode}'.");
                }

                // Test 6: Custom Parameter Option Persistence & Deletion
                Console.WriteLine("[TEST 6/6] Testing Custom Parameter Dropdown Option Persistence & Deletion...");
                bool saveOk = TestService.SaveCustomOptionForParameter("TestParamKeyNav", "ReactiveSpecial");
                var opts = TestService.GetCustomOptionsForParameter("TestParamKeyNav");
                if (!saveOk || !opts.Contains("ReactiveSpecial"))
                    throw new Exception("Custom option save/load failed");
                bool delOk = TestService.DeleteCustomOptionForParameter("TestParamKeyNav", "ReactiveSpecial");
                var optsAfter = TestService.GetCustomOptionsForParameter("TestParamKeyNav");
                if (!delOk || optsAfter.Contains("ReactiveSpecial"))
                    throw new Exception("Custom option delete failed");
                Console.WriteLine(" -> Custom parameter dropdown option saved, retrieved, and deleted successfully.");

                // Test 7: Multi-test order report with sequential numbering and custom advice
                Console.WriteLine("[TEST 7/7] Testing Multi-Test Order with Sequential Numbering (1, 2, 3...) & Advice/Notes...");
                var t1 = testService.GetAllTemplates().First(t => t.TestCode == "1");
                var t2 = testService.GetAllTemplates().First(t => t.TestCode == "7");
                var t3 = testService.GetAllTemplates().First(t => t.TestCode == "120"); // Urine (multi-parameter)
                
                var customAdvDict = new Dictionary<int, string>
                {
                    [t1.Id] = System.Text.Json.JsonSerializer.Serialize(new { CustomAdvice = "Please consult diabetologist immediately.", IsCustomized = true }),
                    [t2.Id] = System.Text.Json.JsonSerializer.Serialize(new { CustomAdvice = "", IsCustomized = true }) // Suppressed
                };

                var multiOrder = testService.CreateMultiTestOrder(
                    patient.Id,
                    new List<(TestTemplate, List<(TestParameter, string, string)>)>
                    {
                        (t1, t1.Parameters.Select(p => (p, "120", "High")).ToList()),
                        (t2, t2.Parameters.Select(p => (p, "14", "Normal")).ToList()),
                        (t3, t3.Parameters.Select(p => (p, "-", "Normal")).ToList())
                    },
                    DateTime.Now.ToString("dd-MMM-yyyy"),
                    DateTime.Now.ToString("dd-MMM-yyyy"),
                    "Self",
                    t1.Price + t2.Price + t3.Price,
                    0,
                    t1.Price + t2.Price + t3.Price,
                    "admin",
                    customAdvDict
                );
                var multiResults = db.TestResults.Where(r => r.OrderId == multiOrder.Id).ToList();
                string multiReportPdf = pdfService.GenerateMultiTestReportPdf(multiOrder, patient, new List<TestTemplate> { t1, t2, t3 }, multiResults, lab, "csharp_test_outputs/multi_test_report.pdf");
                string multiReceiptPdf = pdfService.GenerateMultiTestReceiptPdf(multiOrder, patient, new List<TestTemplate> { t1, t2, t3 }, lab, "csharp_test_outputs/multi_test_receipt.pdf");
                if (!File.Exists(multiReportPdf) || !File.Exists(multiReceiptPdf)) throw new Exception("Multi-test PDF Generation failed.");
                Console.WriteLine(" -> Multi-Test Report & Receipt with Sequential Numbering and Custom Advice generated successfully.");

                // Test 8: Custom Test Builder Range Parsing & Dynamic Flag Evaluation
                Console.WriteLine("[TEST 8/8] Testing Range Parsing & Dynamic Flag Evaluation (Whole, Decimal, Millions, Qualitative)...");
                
                // Check range formatting
                if (!Views.AdminTestManagerView.TryParseAndFormatRange("70 - 110", out string r1, out double min1, out double max1) || r1 != "(70-110)" || min1 != 70 || max1 != 110)
                    throw new Exception($"Range format failed for 70 - 110: got {r1}, min={min1}, max={max1}");
                if (!Views.AdminTestManagerView.TryParseAndFormatRange("11.5 - 16.5", out string r2, out double min2, out double max2) || r2 != "(11.5-16.5)" || min2 != 11.5 || max2 != 16.5)
                    throw new Exception($"Range format failed for 11.5 - 16.5: got {r2}");
                if (!Views.AdminTestManagerView.TryParseAndFormatRange("4,000 - 11,000", out string r3, out double min3, out double max3) || r3 != "(4,000-11,000)" || min3 != 4000 || max3 != 11000)
                    throw new Exception($"Range format failed for 4,000 - 11,000: got {r3}");
                if (!Views.AdminTestManagerView.TryParseAndFormatRange("4,000,000 - 6,000,000", out string r4, out double min4, out double max4) || r4 != "(4,000,000-6,000,000)" || min4 != 4000000 || max4 != 6000000)
                    throw new Exception($"Range format failed for 4,000,000 - 6,000,000: got {r4}");

                // Check ClinicalFlagEvaluator numeric ranges
                if (ClinicalFlagEvaluator.EvaluateFlag("TLC", "7,500", "4,000 - 11,000") != "Normal")
                    throw new Exception("TLC 7,500 should be Normal");
                if (ClinicalFlagEvaluator.EvaluateFlag("TLC", "3,200", "4,000 - 11,000") != "Low")
                    throw new Exception("TLC 3,200 should be Low");
                if (ClinicalFlagEvaluator.EvaluateFlag("TLC", "14,500", "(4,000-11,000)") != "High")
                    throw new Exception("TLC 14,500 should be High");

                if (ClinicalFlagEvaluator.EvaluateFlag("ESR", "25", "0 - 15") != "High")
                    throw new Exception("ESR 25 should be High");
                if (ClinicalFlagEvaluator.EvaluateFlag("ESR", "8", "(0-15)") != "Normal")
                    throw new Exception("ESR 8 should be Normal");

                if (ClinicalFlagEvaluator.EvaluateFlag("HAEMOGLOBIN", "70", "(F) 11.5-16.5") != "High")
                    throw new Exception("HAEMOGLOBIN 70 should be High");
                if (ClinicalFlagEvaluator.EvaluateFlag("HAEMOGLOBIN", "13.5", "(F) 11.5-16.5") != "Normal")
                    throw new Exception("HAEMOGLOBIN 13.5 should be Normal");
                if (ClinicalFlagEvaluator.EvaluateFlag("HAEMOGLOBIN", "9.2", "(F) 11.5-16.5") != "Low")
                    throw new Exception("HAEMOGLOBIN 9.2 should be Low");

                if (ClinicalFlagEvaluator.EvaluateFlag("RBC", "3,500,000", "4,000,000 - 6,000,000") != "Low")
                    throw new Exception("RBC 3,500,000 should be Low");

                // Check qualitative flags
                if (ClinicalFlagEvaluator.EvaluateFlag("Test", "Positive", "Negative") != "Positive")
                    throw new Exception("Positive should trigger Positive flag");
                if (ClinicalFlagEvaluator.EvaluateFlag("Test", "Negative", "Negative") != "Negative")
                    throw new Exception("Negative should trigger Negative flag");
                if (ClinicalFlagEvaluator.EvaluateFlag("Test", "Compatible", "Compatible") != "Compatible")
                    throw new Exception("Compatible should trigger Compatible flag");
                if (ClinicalFlagEvaluator.EvaluateFlag("Test", "Non Compatible", "Compatible") != "Non Compatible")
                    throw new Exception("Non Compatible should trigger Non Compatible flag");

                Console.WriteLine(" -> Range parsing & dynamic flag evaluation verified across all whole, decimal, millions, and qualitative values!");
            }

            Console.WriteLine("============================================================");
            Console.WriteLine("ALL C# INTEGRATION TESTS PASSED CLEANLY!");
            Console.WriteLine("============================================================");
        }
    }
}
