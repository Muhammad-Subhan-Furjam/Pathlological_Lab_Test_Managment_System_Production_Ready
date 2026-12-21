using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PathoLabProCSharp.Models;

namespace PathoLabProCSharp.Data
{
    public static class DbInitializer
    {
        // ============================================================
        // HEALTH PROFILE: only these tests are kept in the DB when
        // PATHOLAB_PROFILE=health (or profile.txt contains "health").
        // Values are the EXACT TestName strings from GetClientTemplates().
        // ============================================================
        private static readonly string[] HealthProfileAllowedTests = new[]
        {
            // Blood Sugar Random
            "2 BLOOD GLUCOSE RANDOM",
            // Blood Sugar Fasting Test
            "1 BLOOD GLUCOSE FASTING",
            // CBC
            "119 CBC (COMPLETE BLOOD COUNT)",
            // Urine sugar
            "5 URINE SUGAR",
            // Hemoglobin (M) / (F) / (CH)
            "7 HAEMOGLOBIN",
            "8 HAEMOGLOBIN",
            "9 HAEMOGLOBIN",
            // HBV  (HBsAg)
            "18 HBSAG",
            "122 VIRAL HEPATITIS REPORT (HBsAg ELISA)",
            // HCV
            "19 ANTI-HCV ANTIBODIES",
            "118 ANTI HCV BY ELISA",
            // Bleeding
            "35 BLEEDING TIME",
            // Clotting (Time)
            "36 CLOTTING TIME",
            // HIV  VDRL
            "48 HIV (AIDS)",
            "54 VDRL (KHAN'S TEST)",
            // CRP
            "89 C-REACTIVE PROTEIN (CRP)",
            // Rh factor
            "87 Rh. ANTIBODIES",
            // ASO titre
            "23 ASO TITRE",
            // ANA
            "86 (ANA)",
            // Urine Pregnancy
            "6 URINE PREGNANCY",
            // Urine Examination
            "120 URINE EXAMINATION",
            // Stool for occult blood
            "91 STOOL FOR OCCULT BLOOD",
            // Stool for H. Pylori (Ag)
            "125 STOOL FOR H.PYLORI ANTIGEN",
            // Urine Ketone
            "92 URINE KETONE BODIES",
            // Stool C/E
            "117 STOOL C/E",
            // H.Pylori (Ab)
            "112 H.PYLORI TEST",
            // Typhidot (IgG/IGm)
            "116 TYPHIDOT (IgG / IgM)",
            // Blood group
            "10 BLOOD GROUP",
            // Malarial Parasite
            "43 MALARIAL PARASITE",
            // ESR
            "34 ESR",
            // TLC
            "33 TLC",
            // Platelet Count
            "90 PLATELETS COUNT"
        };

        /// <summary>
        /// Resolves the active brand ("pasha" or "faseeh").
        /// Order of precedence:
        ///   1. PATHOLAB_BRAND environment variable
        ///   2. brand.txt located next to the executable
        ///   3. "pasha"
        /// Also writes the resolved value back into PATHOLAB_BRAND so
        /// downstream code can simply read the env var.
        /// </summary>
        public static string ResolveBrand()
        {
            string? brand = Environment.GetEnvironmentVariable("PATHOLAB_BRAND");
            if (string.IsNullOrWhiteSpace(brand))
            {
                try
                {
                    string brandFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "brand.txt");
                    if (File.Exists(brandFile))
                        brand = File.ReadAllText(brandFile).Trim();
                }
                catch { }
            }
            if (string.IsNullOrWhiteSpace(brand)) brand = "pasha";
            brand = brand.Trim().ToLowerInvariant();
            if (brand != "faseeh") brand = "pasha";
            Environment.SetEnvironmentVariable("PATHOLAB_BRAND", brand);
            return brand;
        }

        /// <summary>
        /// Resolves the active profile ("full" or "health").
        /// Order of precedence:
        ///   1. PATHOLAB_PROFILE environment variable
        ///   2. profile.txt located next to the executable
        ///   3. "full"
        /// Also writes the resolved value back into PATHOLAB_PROFILE so
        /// downstream code can simply read the env var.
        /// </summary>
        public static string ResolveProfile()
        {
            string? profile = Environment.GetEnvironmentVariable("PATHOLAB_PROFILE");
            if (string.IsNullOrWhiteSpace(profile))
            {
                try
                {
                    string profileFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "profile.txt");
                    if (File.Exists(profileFile))
                        profile = File.ReadAllText(profileFile).Trim();
                }
                catch { }
            }
            if (string.IsNullOrWhiteSpace(profile)) profile = "full";
            profile = profile.Trim().ToLowerInvariant();
            Environment.SetEnvironmentVariable("PATHOLAB_PROFILE", profile);
            return profile;
        }

        /// <summary>
        /// Removes every TestTemplate (and its parameters) not present in
        /// HealthProfileAllowedTests when the active profile is "health".
        /// No-op for "full".
        /// </summary>
        public static void ApplyProfileFilter(PathoLabDbContext context)
        {
            string profile = ResolveProfile();
            if (profile != "health") return;

            var allowed = new HashSet<string>(
                HealthProfileAllowedTests.Select(n => n.Trim().ToUpperInvariant()),
                StringComparer.OrdinalIgnoreCase);

            var allTemplates = context.TestTemplates.Include(t => t.Parameters).ToList();
            var toRemove = allTemplates
                .Where(t => !allowed.Contains((t.TestName ?? "").Trim().ToUpperInvariant()))
                .ToList();

            if (toRemove.Count == 0) return;

            foreach (var t in toRemove)
            {
                if (t.Parameters != null && t.Parameters.Any())
                    context.TestParameters.RemoveRange(t.Parameters);
                context.TestTemplates.Remove(t);
            }

            context.SaveChanges();
        }

        public static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLower();
        }

        public static void Initialize(PathoLabDbContext context)
        {
            // Resolve profile and brand up front so downstream code (e.g., UI filtering & letterhead) can read them.
            ResolveProfile();
            string brand = ResolveBrand();

            context.Database.EnsureCreated();

            // Safe migration: Add Interpretation column to test_parameters if missing
            try
            {
                context.Database.ExecuteSqlRaw("ALTER TABLE test_parameters ADD COLUMN Interpretation TEXT;");
            }
            catch
            {
                // Column already exists or table not yet created
            }

            // Safe migration: Add Remarks column to test_orders if missing
            try
            {
                context.Database.ExecuteSqlRaw("ALTER TABLE test_orders ADD COLUMN Remarks TEXT;");
            }
            catch
            {
                // Column already exists
            }

            // Safe migration: Add ExtraJson column to test_results if missing
            try
            {
                context.Database.ExecuteSqlRaw("ALTER TABLE test_results ADD COLUMN ExtraJson TEXT;");
            }
            catch
            {
                // Column already exists or table not yet created
            }

            // Safe migration: Ensure parameter_custom_options table exists
            try
            {
                context.Database.ExecuteSqlRaw(@"
                    CREATE TABLE IF NOT EXISTS parameter_custom_options (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        ParamName TEXT NOT NULL,
                        CustomValue TEXT NOT NULL,
                        UNIQUE(ParamName, CustomValue)
                    );
                ");
            }
            catch
            {
            }

            // Safe migration: Ensure parameter_hidden_options table exists
            try
            {
                context.Database.ExecuteSqlRaw(@"
                    CREATE TABLE IF NOT EXISTS parameter_hidden_options (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        ParamName TEXT NOT NULL,
                        HiddenValue TEXT NOT NULL,
                        UNIQUE(ParamName, HiddenValue)
                    );
                ");
            }
            catch
            {
            }

            // Safe migration: Auto-populate MinVal/MaxVal and format NormalRange as (low-high) for all test parameters with numeric ranges
            try
            {
                var paramsToUpdate = context.TestParameters.ToList();
                bool changed = false;
                foreach (var p in paramsToUpdate)
                {
                    if (!string.IsNullOrWhiteSpace(p.NormalRange))
                    {
                        var match = Regex.Match(p.NormalRange.Trim(), @"^(?:\(([A-Za-z]+)\)\s*)?\(?\s*([0-9,]+(?:\.[0-9]+)?)\s*(?:-|–|—|\bto\b)\s*([0-9,]+(?:\.[0-9]+)?)\s*\)?$");
                        if (match.Success)
                        {
                            string prefix = match.Groups[1].Success ? $"({match.Groups[1].Value}) " : "";
                            string lowStr = match.Groups[2].Value.Trim();
                            string highStr = match.Groups[3].Value.Trim();
                            if (double.TryParse(lowStr.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out double min) &&
                                double.TryParse(highStr.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out double max))
                            {
                                if (p.MinVal != min || p.MaxVal != max)
                                {
                                    p.MinVal = min;
                                    p.MaxVal = max;
                                    changed = true;
                                }
                                string standardRange = $"{prefix}({lowStr}-{highStr})";
                                if (p.NormalRange != standardRange && !p.NormalRange.StartsWith(prefix + "("))
                                {
                                    p.NormalRange = standardRange;
                                    changed = true;
                                }
                            }
                        }
                    }
                }
                if (changed)
                {
                    context.SaveChanges();
                }
            }
            catch { }

            // 1. Seed Users if empty
            if (!context.Users.Any())
            {
                context.Users.AddRange(
                    new User
                    {
                        Username = "admin",
                        PasswordHash = HashPassword("admin123"),
                        Role = "admin",
                        FullName = "System Administrator"
                    },
                    new User
                    {
                        Username = "employee",
                        PasswordHash = HashPassword("employee123"),
                        Role = "employee",
                        FullName = "Lab Technician / Operator"
                    }
                );
                context.SaveChanges();
            }

            // 2. Seed / Update Lab Settings based on active brand (Pasha Lab or Faseeh Lab)
            var lab = context.LabSettings.FirstOrDefault();
            if (brand == "faseeh")
            {
                if (lab == null)
                {
                    context.LabSettings.Add(new LabSettings
                    {
                        LabName = "Faseeh Lab",
                        Subtitle = "Diagnostic Centre",
                        Phone = "0322-7821322 - 0300-7713504",
                        Address = "Tehseel Road, Opp Midrissa -Tul-Banat, Chiniot.",
                        ConsultantName = "Dr. Mansoor Ali Khan (Late)",
                        ConsultantDegrees = "M.B.B.S.(PB) R.M.P.",
                        RegisteredAt = "Faseeh_Lab_Chiniot",
                        PoweredBy = "Faseeh Lab Diagnostic Centre"
                    });
                    context.SaveChanges();
                }
                else
                {
                    lab.LabName = "Faseeh Lab";
                    lab.Subtitle = "Diagnostic Centre";
                    lab.Phone = "0322-7821322 - 0300-7713504";
                    lab.Address = "Tehseel Road, Opp Midrissa -Tul-Banat, Chiniot.";
                    lab.ConsultantName = "Dr. Mansoor Ali Khan (Late)";
                    lab.ConsultantDegrees = "M.B.B.S.(PB) R.M.P.";
                    lab.RegisteredAt = "Faseeh_Lab_Chiniot";
                    lab.PoweredBy = "Faseeh Lab Diagnostic Centre";
                    context.SaveChanges();
                }
            }
            else if (lab == null)
            {
                context.LabSettings.Add(new LabSettings
                {
                    LabName = "Pasha Lab",
                    Subtitle = "Diagnostic & Pathology Research Center",
                    Phone = "0322-7821322",
                    Address = "Degree College Road, Near Ali Hospital, Chiniot",
                    ConsultantName = "Dr. Najaf Ali Pasha",
                    ConsultantDegrees = "M.B.B.S (PB), FCPS (Medicine) - Specialist in Internal Medicine, Diabetes & Gastroenterology",
                    RegisteredAt = "Pasha_Lab_Chiniot",
                    PoweredBy = "Pasha Medical Centre"
                });
                context.SaveChanges();
            }
            else
            {
                lab.LabName = "Pasha Lab";
                lab.Subtitle = "Diagnostic & Pathology Research Center";
                lab.Phone = "0322-7821322";
                if (string.IsNullOrWhiteSpace(lab.Address) ||
                    lab.Address.Contains('\n') ||
                    lab.Address.Trim().Equals("Degree college road", StringComparison.OrdinalIgnoreCase) ||
                    !lab.Address.Contains("Chiniot", StringComparison.OrdinalIgnoreCase))
                {
                    lab.Address = "Degree College Road, Near Ali Hospital, Chiniot";
                }
                lab.ConsultantName = "Dr. Najaf Ali Pasha";
                lab.ConsultantDegrees = "M.B.B.S (PB), FCPS (Medicine) - Specialist in Internal Medicine, Diabetes & Gastroenterology";
                lab.RegisteredAt = "Pasha_Lab_Chiniot";
                lab.PoweredBy = "Pasha Medical Centre";
                context.SaveChanges();
            }

            // 3. Remove all old tests and seed the client's exact numbered tests
            EnsureClientTestsSeeded(context);

            // 4. NEW: If PATHOLAB_PROFILE=health, prune everything except the 29 allowed tests
            ApplyProfileFilter(context);
        }

        public static void EnsureClientTestsSeeded(PathoLabDbContext context)
        {
            var clientTemplates = GetClientTemplates();
            var existingTemplates = context.TestTemplates.Include(t => t.Parameters).ToList();

            bool addedAny = false;
            foreach (var template in clientTemplates)
            {
                var existing = existingTemplates.FirstOrDefault(e => e.TestCode == template.TestCode);
                if (existing == null)
                {
                    context.TestTemplates.Add(template);
                    addedAny = true;
                }
                else if (template.TestCode == "115")
                {
                    if (existing.Parameters.Count < template.Parameters.Count ||
                        !existing.Parameters.Any(p => p.ParamName.Equals("Type", StringComparison.OrdinalIgnoreCase)))
                    {
                        context.TestParameters.RemoveRange(existing.Parameters);
                        existing.Parameters.Clear();
                        int pOrder = 0;
                        foreach (var p in template.Parameters)
                        {
                            p.TemplateId = existing.Id;
                            p.ParamOrder = pOrder++;
                            existing.Parameters.Add(p);
                        }
                        addedAny = true;
                    }
                }
                else if (template.TestCode == "114")
                {
                    if (!existing.Parameters.Any(p => p.ParamName.Equals("Donor Name", StringComparison.OrdinalIgnoreCase)))
                    {
                        var donorNameParam = new TestParameter
                        {
                            TemplateId = existing.Id,
                            ParamCode = "P_114_0",
                            ParamName = "Donor Name",
                            DefaultVal = "-",
                            ParamOrder = 0
                        };
                        foreach (var p in existing.Parameters)
                        {
                            p.ParamOrder++;
                        }
                        existing.Parameters.Insert(0, donorNameParam);
                        addedAny = true;
                    }
                }
            }

            if (addedAny)
            {
                context.SaveChanges();
            }
        }

        public static List<TestTemplate> GetClientTemplates()
        {
            var list = new List<TestTemplate>();

            void AddT(string num, string name, string unit, string normal, string dept, double price, double min = 0, double max = 0)
            {
                var t = new TestTemplate
                {
                    TestCode = num,
                    TestName = name,
                    Department = dept,
                    FormatType = "standard",
                    Price = price,
                    Comments = "Screening test. Please correlate clinically.",
                    Disclaimer = "This report is digitally generated and doesn't need signature."
                };

                t.Parameters.Add(new TestParameter
                {
                    ParamCode = $"P_{num}",
                    ParamName = name,
                    Unit = string.IsNullOrWhiteSpace(unit) ? null : unit,
                    NormalRange = string.IsNullOrWhiteSpace(normal) ? null : normal,
                    MinVal = min,
                    MaxVal = max,
                    DefaultVal = min > 0 ? ((min + max) / 2.0).ToString("0.##") : "",
                    ParamOrder = 0
                });

                list.Add(t);
            }

            // Left Column (Tests 1 to 50)
            AddT("1", "1 BLOOD GLUCOSE FASTING", "mg/dl", "60-100", "Clinical Biochemistry", 300, 60, 100);
            AddT("2", "2 BLOOD GLUCOSE RANDOM", "mg/dl", "100-140", "Clinical Biochemistry", 300, 100, 140);
            AddT("5", "5 URINE SUGAR", "", "Negative", "Clinical Pathology", 200);
            AddT("6", "6 URINE PREGNANCY", "", "Negative", "Clinical Pathology", 300);
            AddT("7", "7 HAEMOGLOBIN", "g/dl", "(M) 13-18", "Haematology", 300, 13, 18);
            AddT("8", "8 HAEMOGLOBIN", "g/dl", "(F) 11.5-16.5", "Haematology", 300, 11.5, 16.5);
            AddT("9", "9 HAEMOGLOBIN", "g/dl", "(CH) 12-16", "Haematology", 300, 12, 16);
            AddT("10", "10 BLOOD GROUP", "-", "A/B/AB/O Positive/Negative", "Haematology", 300);
            AddT("11", "11 BILIRUBIN TOTAL", "mg/dl", "0.1-1.1", "Clinical Biochemistry", 400, 0.1, 1.1);
            AddT("12", "12 BILIRUBIN DIRECT", "mg/dl", "UP TO 0.25", "Clinical Biochemistry", 600, 0, 0.25);
            AddT("13", "13 BILIRUBIN INDIRECT", "mg/dl", "0.1-0.75", "Clinical Biochemistry", 400, 0.1, 0.75);
            AddT("14", "14 SGPT (ALT)", "U/L", "(M) UP TO 40", "Clinical Biochemistry", 400, 0, 40);
            AddT("15", "15 SGPT (ALT)", "U/L", "(F) UP TO 32", "Clinical Biochemistry", 400, 0, 32);
            AddT("16", "16 SERUM ALKALINE PHOS", "U/L", "(AD) 9-35", "Clinical Biochemistry", 400, 9, 35);
            AddT("17", "17 SERUM ALKALINE PHOS", "U/L", "(CH) 35-100", "Clinical Biochemistry", 400, 35, 100);
            AddT("18", "18 HBSAG", "-", "Negative", "Serology", 500);
            AddT("19", "19 ANTI-HCV ANTIBODIES", "-", "Negative", "Serology", 500);
            AddT("20", "20 SERUM URIC ACID", "mg/dl", "(M) 3.4-7.0", "Clinical Biochemistry", 400, 3.4, 7.0);
            AddT("21", "21 SERUM URIC ACID", "mg/dl", "(F) 2.4-5.7", "Clinical Biochemistry", 400, 2.4, 5.7);
            AddT("22", "22 R.A.FACTOR", "IU/ml", "Negative (< 8.0)", "Immunology", 500);
            AddT("23", "23 ASO TITRE", "IU/ml", "Negative (< 200)", "Immunology", 500);
            AddT("24", "24 BLOOD UREA", "mg/dl", "20-45", "Clinical Biochemistry", 400, 20, 45);
            AddT("25", "25 BLOOD UREA (BUN)", "mg/dl", "08-20", "Clinical Biochemistry", 400, 8, 20);
            AddT("26", "26 SERUM CREATININE", "mg/dl", "(M) 0.7-1.1", "Clinical Biochemistry", 400, 0.7, 1.1);
            AddT("27", "27 SERUM CREATININE", "mg/dl", "(F) 0.6-0.9", "Clinical Biochemistry", 400, 0.6, 0.9);
            AddT("28", "28 TOTAL LIPIDS", "mg/dl", "400-1000", "Clinical Biochemistry", 500, 400, 1000);
            AddT("29", "29 SERUM TRIGLYCRIDE", "mg/dl", "60-200", "Clinical Biochemistry", 500, 60, 200);
            AddT("30", "30 SERUM CHOLESTEROL", "mg/dl", "150-200", "Clinical Biochemistry", 500, 150, 200);
            AddT("31", "31 HDL", "mg/dl", "28-60", "Clinical Biochemistry", 500, 28, 60);
            AddT("32", "32 LDL", "mg/dl", "110-170", "Clinical Biochemistry", 500, 110, 170);
            AddT("33", "33 TLC", "/[cu.mm]", "4000-11000", "Haematology", 300, 4000, 11000);
            AddT("34", "34 ESR", "mm/1st Hr", "0-15", "Haematology", 200, 0, 15);
            AddT("35", "35 BLEEDING TIME", "minutes", "1-5", "Haematology", 300, 1, 5);
            AddT("36", "36 CLOTTING TIME", "minutes", "5-10", "Haematology", 300, 5, 10);
            AddT("37", "37 PROTHROMBIN TIME", "seconds", "control 15", "Haematology", 400, 11, 16);
            AddT("38", "38 SERUM SODIUM", "meq/l", "135-145", "Clinical Biochemistry", 400, 135, 145);
            AddT("39", "39 SERUM POTASSIUM", "meq/l", "3.5-5.4", "Clinical Biochemistry", 400, 3.5, 5.4);
            AddT("40", "40 SERUM CHLORIDE", "meq/l", "98-108", "Clinical Biochemistry", 400, 98, 108);
            AddT("41", "41 SERUM BICARBONATE", "meq/l", "23-33", "Clinical Biochemistry", 400, 23, 33);
            AddT("42", "42 SERUM CALCIUM", "meq/l", "8.5-10.5", "Clinical Biochemistry", 400, 8.5, 10.5);
            AddT("43", "43 MALARIAL PARASITE", "-", "Negative", "Haematology", 300);
            AddT("44", "44 SERUM PROTEIN TOTAL", "g/dl", "6.2-8.5", "Clinical Biochemistry", 400, 6.2, 8.5);
            AddT("45", "45 SERUM ALBUMIN", "g/dl", "3.5-5.4", "Clinical Biochemistry", 400, 3.5, 5.4);
            AddT("46", "46 SERUM GLOBULIN", "g/dl", "1.8-2", "Clinical Biochemistry", 400, 1.8, 2.0);
            AddT("47", "47 A/G RATIO", "Ratio", "1.2-2.2", "Clinical Biochemistry", 300, 1.2, 2.2);
            AddT("48", "48 HIV (AIDS)", "-", "Non-Reactive", "Serology", 600);
            AddT("49", "49 SERUM IRON", "µg/dl", "41-125", "Clinical Biochemistry", 500, 41, 125);
            AddT("50", "50 TIBC", "µg/dl", "250-398", "Clinical Biochemistry", 500, 250, 398);

            // Right Column (Tests 51 to 113)
            AddT("51", "51 SERUM FERRITIN", "ng/ml", "20-250", "Clinical Biochemistry", 800, 20, 250);
            AddT("53", "53 (PSA)", "ng/ml", "< 4.0", "Tumor Markers", 1200, 0, 4.0);
            AddT("54", "54 VDRL (KHAN'S TEST)", "-", "Non-Reactive", "Serology", 400);
            AddT("55", "55 SERUM AMYLASE", "AU/dl", "0-897", "Clinical Biochemistry", 600, 0, 897);
            AddT("56", "56 URINE AMYLASE", "AU/dl", "0-260", "Clinical Biochemistry", 600, 0, 260);
            AddT("57", "57 SGOT (AST)", "U/L", "08-40", "Clinical Biochemistry", 400, 8, 40);
            AddT("58", "58 LDH", "U/L", "230-460", "Clinical Biochemistry", 500, 230, 460);
            AddT("59", "59 C.P.K", "U/L", "24-195", "Clinical Biochemistry", 600, 24, 195);
            AddT("60", "60 CK-MB", "U/L", "0-25", "Clinical Biochemistry", 700, 0, 25);
            AddT("61", "61 SERUM T-3", "n mol/l", "1.49-7.60", "Endocrinology", 700, 1.49, 7.60);
            AddT("62", "62 SERUM T-4", "n mol/l", "71.2-141", "Endocrinology", 700, 71.2, 141);
            AddT("63", "63 SERUM TSH", "m I U/L", "0.3-6.2", "Endocrinology", 700, 0.3, 6.2);
            AddT("65", "65 SERUM PHOSPHORUS (AD)", "mg/dl", "2.5-4.8", "Clinical Biochemistry", 400, 2.5, 4.8);
            AddT("66", "66 SERUM PHOSPHORUS (CH)", "mg/dl", "4.0-7.0", "Clinical Biochemistry", 400, 4.0, 7.0);
            AddT("68", "68 24 Hrs.URINE PHOSPH", "mg", "0.5-2.2", "Clinical Biochemistry", 500, 0.5, 2.2);
            AddT("69", "69 24 Hrs.URINE NAGH", "mg", "50-150", "Clinical Biochemistry", 500, 50, 150);
            AddT("70", "70 24 Hrs.URINE PROT", "mg", "28-141", "Clinical Biochemistry", 500, 28, 141);
            AddT("71", "71 24 Hrs.URINE URIC ACID", "mg", "250-500", "Clinical Biochemistry", 500, 250, 500);
            AddT("72", "72 24 Hrs.URINE VOLUME", "ml/24 Hrs.", "800-2000 ml", "Clinical Pathology", 300, 800, 2000);
            AddT("73", "73 URINE ALBUMIN", "-", "Nil", "Clinical Pathology", 200);
            AddT("74", "74 24 Hrs.URINE CALCIUM", "mg", "60-200", "Clinical Biochemistry", 500, 60, 200);
            AddT("75", "75 CREATININE CLEARANCE", "ml/min", "90-130", "Clinical Biochemistry", 700, 90, 130);
            AddT("76", "76 ACID PHOSPHATASE TOTAL", "U/L", "UP TO 4.7", "Clinical Biochemistry", 600, 0, 4.7);
            AddT("78", "78 RATICULOCYTE COUNT", "%", "0.5-2.0 %", "Haematology", 400, 0.5, 2.0);
            AddT("79", "79 RETICULOCYTE COUNT", "%", "0.5-2.0 %", "Haematology", 400, 0.5, 2.0);
            AddT("80", "80 APTT", "seconds", "Control 42 sec", "Haematology", 500, 30, 45);
            AddT("81", "81 FOETAU HAEMOGLOBIN", "%", "< 1.0 %", "Haematology", 600, 0, 1.0);
            AddT("82", "82 INR", "Ratio", "0.8-1.2", "Haematology", 400, 0.8, 1.2);
            AddT("83", "83 HAEMATOCRIT (PCV)", "%", "(M) 40-50", "Haematology", 300, 40, 50);
            AddT("84", "84 HAEMATOCRIT (PCV)", "%", "(F) 36-46", "Haematology", 300, 36, 46);
            AddT("85", "85 SERUM PROGESTERON", "ng/ml", "0-70", "Endocrinology", 1000, 0, 70);
            AddT("86", "86 (ANA)", "-", "Negative", "Immunology", 800);
            AddT("87", "87 Rh. ANTIBODIES", "-", "Negative", "Haematology", 500);
            AddT("88", "88 PUS FOR AFB", "-", "Negative", "Microbiology", 400);
            AddT("89", "89 C-REACTIVE PROTEIN (CRP)", "mg/L", "0-6", "Immunology", 500, 0, 6);
            AddT("90", "90 PLATELETS COUNT", "/[cu.mm]", "1.5-4.5 Lakh", "Haematology", 300, 150000, 450000);
            AddT("91", "91 STOOL FOR OCCULT BLOOD", "-", "Negative", "Clinical Pathology", 300);
            AddT("92", "92 URINE KETONE BODIES", "-", "Negative", "Clinical Pathology", 200);
            AddT("104", "104 SERUM ALKALINE PHOS", "U/L", "98-279", "Clinical Biochemistry", 400, 98, 279);
            AddT("105", "105 MICRO URINE ALBUMIN", "mg/L", "UP TO 20", "Clinical Pathology", 600, 0, 20);
            AddT("106", "106 COOMBS TEST DIRECT", "-", "Negative", "Haematology", 500);
            AddT("107", "107 COOMBS TEST INDIRECT", "-", "Negative", "Haematology", 500);
            AddT("108", "108 TOTAL R.B.C", "M/µL", "4.5-6.5 M/uL", "Haematology", 300, 4.5, 6.5);
            AddT("109", "109 HbA1C", "%", "< 5.7% (Normal), 5.7-6.4% (Pre-diabetic), >= 6.5% (Diabetic)", "Special Chemistry", 800, 0, 7);
            AddT("110", "110 SERUM PROLACTIN", "ng/ml", "(M) 2.1-17", "Endocrinology", 800, 2.1, 17);
            AddT("111", "111 SERUM PROLACTIN", "ng/ml", "(F) 2.9-29.9", "Endocrinology", 800, 2.9, 29.9);
            AddT("112", "112 H.PYLORI TEST", "-", "Negative", "Serology", 500);
            AddT("113", "113 SERUM ALKALINE PHOS", "U/L", "CH 98-279", "Clinical Biochemistry", 400, 98, 279);

            void AddMulti(string num, string name, string dept, double price, List<TestParameter> parameters)
            {
                var t = new TestTemplate
                {
                    TestCode = num,
                    TestName = name,
                    Department = dept,
                    FormatType = "standard",
                    Price = price,
                    Comments = "Screening test. Please correlate clinically.",
                    Disclaimer = "This report is digitally generated and doesn't need signature."
                };
                int pOrder = 0;
                foreach (var p in parameters)
                {
                    p.ParamOrder = pOrder++;
                    t.Parameters.Add(p);
                }
                list.Add(t);
            }

            // Test 114: Blood Grouping, Cross Match & Donor Screening
            AddMulti("114", "114 BLOOD GROUP & CROSS MATCH", "Haematology", 800, new List<TestParameter>
            {
                new() { ParamCode = "P_114_0", ParamName = "Donor Name", DefaultVal = "-" },
                new() { ParamCode = "P_114_1", ParamName = "Donor Blood Group", DefaultVal = "\"O\"" },
                new() { ParamCode = "P_114_2", ParamName = "Donor Rh Factor", DefaultVal = "Positive" },
                new() { ParamCode = "P_114_3", ParamName = "Donor CNIC", DefaultVal = "-" },
                new() { ParamCode = "P_114_4", ParamName = "Donor Contact Number", DefaultVal = "-" },
                new() { ParamCode = "P_114_5", ParamName = "HbsAg (Screening)", NormalRange = "Negative", DefaultVal = "Negative" },
                new() { ParamCode = "P_114_6", ParamName = "Anti HCV (Screening)", NormalRange = "Negative", DefaultVal = "Negative" },
                new() { ParamCode = "P_114_7", ParamName = "Anti HIV - 1 & 2 (ICT)", NormalRange = "Negative", DefaultVal = "Negative" },
                new() { ParamCode = "P_114_8", ParamName = "Syphilis (VDRL)", NormalRange = "Negative", DefaultVal = "Negative" },
                new() { ParamCode = "P_114_9", ParamName = "Malaria Parasite (MP)", NormalRange = "Negative", DefaultVal = "Negative" },
                new() { ParamCode = "P_114_10", ParamName = "Donor HB", Unit = "g/dl", NormalRange = "13-18", DefaultVal = "15.5" },
                new() { ParamCode = "P_114_11", ParamName = "Recipient Name", DefaultVal = "-" },
                new() { ParamCode = "P_114_12", ParamName = "Patient Blood Group", DefaultVal = "\"O\"" },
                new() { ParamCode = "P_114_13", ParamName = "Patient Rh Factor", DefaultVal = "Positive" },
                new() { ParamCode = "P_114_14", ParamName = "Compatibility", NormalRange = "Compatible", DefaultVal = "Reaction between recipient serum and donor red blood cells are compatible at immediate spin, albumin and coomb's phase." }
            });

            // Test 115: Semen Analysis
            AddMulti("115", "115 SEMEN ANALYSIS", "Clinical Pathology", 800, new List<TestParameter>
            {
                new() { ParamCode = "P_115_0A", ParamName = "Type", NormalRange = "Manual", DefaultVal = "MANUAL" },
                new() { ParamCode = "P_115_0B", ParamName = "Place of Collection", NormalRange = "Lab / Home", DefaultVal = "LAB" },
                new() { ParamCode = "P_115_0C", ParamName = "Brought By", NormalRange = "Self", DefaultVal = "SELF" },
                new() { ParamCode = "P_115_1", ParamName = "Abstinence", Unit = "Days", NormalRange = "3-5", DefaultVal = "4" },
                new() { ParamCode = "P_115_2", ParamName = "Quantity (Volume)", Unit = "ml", NormalRange = "1.5-5.0", DefaultVal = "2.0" },
                new() { ParamCode = "P_115_3", ParamName = "Colour", NormalRange = "Creamy White", DefaultVal = "CREAMY WHITE" },
                new() { ParamCode = "P_115_4", ParamName = "Reaction", NormalRange = "Alkaline", DefaultVal = "ALKALINE" },
                new() { ParamCode = "P_115_5", ParamName = "Consistency", NormalRange = "Normal / Thin", DefaultVal = "THIN" },
                new() { ParamCode = "P_115_6", ParamName = "Odour", NormalRange = "Specific", DefaultVal = "-" },
                new() { ParamCode = "P_115_7", ParamName = "Liquefaction Time", Unit = "minutes", NormalRange = "Within 30 min", DefaultVal = "30" },
                new() { ParamCode = "P_115_8", ParamName = "Viscosity", NormalRange = "Normal", DefaultVal = "Viscous" },
                new() { ParamCode = "P_115_9", ParamName = "pH", NormalRange = "7.2 - 8.0", DefaultVal = "7.5" },
                new() { ParamCode = "P_115_10", ParamName = "Total Sperm Count", Unit = "million/ml", NormalRange = "40 - 100", DefaultVal = "60" },
                new() { ParamCode = "P_115_11", ParamName = "Actively Motile", Unit = "%", NormalRange = "> 40 %", DefaultVal = "50" },
                new() { ParamCode = "P_115_12", ParamName = "Sluggish", Unit = "%", DefaultVal = "25" },
                new() { ParamCode = "P_115_13", ParamName = "Dead (Non Motile)", Unit = "%", DefaultVal = "25" },
                new() { ParamCode = "P_115_14", ParamName = "Abnormal Forms", Unit = "%", DefaultVal = "18" },
                new() { ParamCode = "P_115_15", ParamName = "Head: Micro", Unit = "%", DefaultVal = "0" },
                new() { ParamCode = "P_115_16", ParamName = "Head: Macro", Unit = "%", DefaultVal = "0" },
                new() { ParamCode = "P_115_17", ParamName = "Head: Double", Unit = "%", DefaultVal = "0" },
                new() { ParamCode = "P_115_18", ParamName = "Head: Pointed", Unit = "%", DefaultVal = "0" },
                new() { ParamCode = "P_115_19", ParamName = "Mid-Piece: Absent", Unit = "%", DefaultVal = "0" },
                new() { ParamCode = "P_115_20", ParamName = "Mid-Piece: Swollen", Unit = "%", DefaultVal = "0" },
                new() { ParamCode = "P_115_21", ParamName = "Mid-Piece: Bifurcated", Unit = "%", DefaultVal = "0" },
                new() { ParamCode = "P_115_22", ParamName = "Tail: Absent", Unit = "%", DefaultVal = "0" },
                new() { ParamCode = "P_115_23", ParamName = "Tail: Curled", Unit = "%", DefaultVal = "0" },
                new() { ParamCode = "P_115_24", ParamName = "Tail: Double", Unit = "%", DefaultVal = "0" },
                new() { ParamCode = "P_115_25", ParamName = "Tail: Small", Unit = "%", DefaultVal = "0" },
                new() { ParamCode = "P_115_26", ParamName = "Pus Cells (WBC)", Unit = "/HPF", NormalRange = "0-4", DefaultVal = "1-2" },
                new() { ParamCode = "P_115_27", ParamName = "R.B.C's", Unit = "/HPF", NormalRange = "Nil", DefaultVal = "NiL" },
                new() { ParamCode = "P_115_28", ParamName = "Epithelial Cells", Unit = "/HPF", NormalRange = "Nil", DefaultVal = "NiL" },
                new() { ParamCode = "P_115_29", ParamName = "Others / Debris", DefaultVal = "Nil" },
                new() { ParamCode = "P_115_30", ParamName = "Conclusion", DefaultVal = "Normozoospermia" }
            });

            // Test 116: Typhidot (IgG / IgM)
            string typhidotInterp = "IgM Positive Only: Acute Typhoid Fever\n" +
                                   "IgM & IgG Positive: Acute Typhoid Fever (Middle Stage)\n" +
                                   "IgG Positive Only: Implication for the presence or reinfection or previous infection (In which case current fever may be due to typhoid). It is important that interpretation be made together to diagnose if the patient is currently having typhoid.\n" +
                                   "IgM & IgG Negative: Probably not typhoid. Implications for the presence of IgG antibodies include previous infection (in which case current fever may not be due to typhoid), or relapse or re-infection. Therefore, it is important that interpretation be made together with the clinical symptoms in order to diagnose, if the patient is currently having typhoid.";

            AddMulti("116", "116 TYPHIDOT (IgG / IgM)", "Serology", 600, new List<TestParameter>
            {
                new() { ParamCode = "P_116_1", ParamName = "Typhidot IgM (Screening)", NormalRange = "Negative", DefaultVal = "Negative", Interpretation = typhidotInterp },
                new() { ParamCode = "P_116_2", ParamName = "Typhidot IgG (Screening)", NormalRange = "Negative", DefaultVal = "Negative" }
            });

            // Test 117: Stool Complete Examination (Stool C/E)
            AddMulti("117", "117 STOOL C/E", "Clinical Pathology", 400, new List<TestParameter>
            {
                new() { ParamCode = "P_117_1", ParamName = "Colour", NormalRange = "Brownish", DefaultVal = "Brownish" },
                new() { ParamCode = "P_117_2", ParamName = "Consistency", NormalRange = "Formed", DefaultVal = "SEMISOLID" },
                new() { ParamCode = "P_117_3", ParamName = "Mucus", NormalRange = "Negative", DefaultVal = "Present" },
                new() { ParamCode = "P_117_4", ParamName = "Fresh Blood", NormalRange = "Negative", DefaultVal = "Negative" },
                new() { ParamCode = "P_117_5", ParamName = "Worms", NormalRange = "Nil", DefaultVal = "Fecal" },
                new() { ParamCode = "P_117_6", ParamName = "Pus Cells", Unit = "/HPF", NormalRange = "0-2", DefaultVal = "5 - 6" },
                new() { ParamCode = "P_117_7", ParamName = "R.B.C", Unit = "/HPF", NormalRange = "Nil", DefaultVal = "NiL" },
                new() { ParamCode = "P_117_8", ParamName = "Cyst / Ova", Unit = "/HPF", NormalRange = "Not seen", DefaultVal = "not seen" },
                new() { ParamCode = "P_117_9", ParamName = "Parasite", Unit = "/HPF", NormalRange = "Not seen", DefaultVal = "Not Seen" },
                new() { ParamCode = "P_117_10", ParamName = "Bacteria", DefaultVal = "++" },
                new() { ParamCode = "P_117_11", ParamName = "Undigested Food Particles", Unit = "/HPF", NormalRange = "Absent", DefaultVal = "Absent" }
            });

            // Test 118: Anti HCV by ELISA
            string antiHcvInterp = "NOTE:\n" +
                                   "I- Borderline cases should be repeated after 6- 8 weeks or confirmed by Real Time PCR.\n" +
                                   "II- Positive cases should be confirmed by Real Time PCR.";

            AddMulti("118", "118 ANTI HCV BY ELISA", "Serology", 1200, new List<TestParameter>
            {
                new() { ParamCode = "P_118_1", ParamName = "Anti HCV by ELISA", NormalRange = "Cut Off: 1.000 (Non-Reactive)", DefaultVal = "Non-Reactive", Interpretation = antiHcvInterp }
            });

            // Test 119: CBC (Complete Blood Count with ESR)
            string cbcInterp = "Lab values should always be correlated with clinical picture. Normal Range(s) and Unit(s) shown are most recent results.";
            AddMulti("119", "119 CBC (COMPLETE BLOOD COUNT)", "Haematology", 500, new List<TestParameter>
            {
                new() { ParamCode = "P_119_1", ParamName = "HB (Hemoglobin)", Unit = "g/dl", NormalRange = "12.0 - 16.0", DefaultVal = "13.5", Interpretation = cbcInterp },
                new() { ParamCode = "P_119_2", ParamName = "WBC (Total Leukocyte Count)", Unit = "/cmm", NormalRange = "4,000 - 11,000", DefaultVal = "6,500" },
                new() { ParamCode = "P_119_3", ParamName = "Total RBC", Unit = "x10^12/l", NormalRange = "4.0 - 6.0", DefaultVal = "5.1" },
                new() { ParamCode = "P_119_4", ParamName = "Platelets", Unit = "/µL", NormalRange = "150,000 - 450,000", DefaultVal = "211,000" },
                new() { ParamCode = "P_119_5", ParamName = "HCT (Hematocrit / PCV)", Unit = "%", NormalRange = "36 - 46", DefaultVal = "42.3" },
                new() { ParamCode = "P_119_6", ParamName = "MCV", Unit = "fl", NormalRange = "75 - 85", DefaultVal = "82.5" },
                new() { ParamCode = "P_119_7", ParamName = "MCH", Unit = "pg", NormalRange = "26 - 32", DefaultVal = "26.5" },
                new() { ParamCode = "P_119_8", ParamName = "MCHC", Unit = "g/dl", NormalRange = "30 - 35", DefaultVal = "32.1" },
                new() { ParamCode = "P_119_9", ParamName = "Neutrophils", Unit = "%", NormalRange = "40 - 70", DefaultVal = "48" },
                new() { ParamCode = "P_119_10", ParamName = "Lymphocytes", Unit = "%", NormalRange = "20 - 45", DefaultVal = "47" },
                new() { ParamCode = "P_119_11", ParamName = "Eosinophils", Unit = "%", NormalRange = "1 - 5", DefaultVal = "03" },
                new() { ParamCode = "P_119_12", ParamName = "Monocytes", Unit = "%", NormalRange = "2 - 8", DefaultVal = "03" },
                new() { ParamCode = "P_119_13", ParamName = "ESR (Erythrocyte Sedimentation Rate)", Unit = "mm/1Hr", NormalRange = "1 - 20", DefaultVal = "10" }
            });

            // Test 120: Urine Examination (Complete Examination)
            AddMulti("120", "120 URINE EXAMINATION", "Clinical Pathology", 400, new List<TestParameter>
            {
                new() { ParamCode = "P_120_1", ParamName = "Quantity", Unit = "ml", DefaultVal = "20 ml" },
                new() { ParamCode = "P_120_2", ParamName = "Colour", NormalRange = "Pale Yellow", DefaultVal = "YELLOW" },
                new() { ParamCode = "P_120_3", ParamName = "Turbidity", NormalRange = "Clear / Nil", DefaultVal = "NIL" },
                new() { ParamCode = "P_120_4", ParamName = "Deposit", NormalRange = "Nil", DefaultVal = "NIL" },
                new() { ParamCode = "P_120_5", ParamName = "pH", NormalRange = "4.5 - 8.0", DefaultVal = "5.0" },
                new() { ParamCode = "P_120_6", ParamName = "Sp. Gravity", NormalRange = "1.005 - 1.030", DefaultVal = "1020" },
                new() { ParamCode = "P_120_7", ParamName = "Albumin (Protein)", NormalRange = "Nil", DefaultVal = "NIL" },
                new() { ParamCode = "P_120_8", ParamName = "Sugar (Glucose)", NormalRange = "Nil", DefaultVal = "NIL" },
                new() { ParamCode = "P_120_9", ParamName = "Acetone (Ketones)", NormalRange = "Nil", DefaultVal = "NIL" },
                new() { ParamCode = "P_120_10", ParamName = "Bilirubin", NormalRange = "Nil", DefaultVal = "NIL" },
                new() { ParamCode = "P_120_11", ParamName = "Urobilinogen", NormalRange = "Normal", DefaultVal = "NORMAL" },
                new() { ParamCode = "P_120_12", ParamName = "Blood", NormalRange = "Nil", DefaultVal = "NIL" },
                new() { ParamCode = "P_120_13", ParamName = "Pus Cells", Unit = "/HPF", NormalRange = "0-5", DefaultVal = "1-2" },
                new() { ParamCode = "P_120_14", ParamName = "R.B.C's", Unit = "/HPF", NormalRange = "Nil", DefaultVal = "NIL" },
                new() { ParamCode = "P_120_15", ParamName = "Epithelial Cells", Unit = "/HPF", NormalRange = "Nil", DefaultVal = "NIL" },
                new() { ParamCode = "P_120_16", ParamName = "Cast", Unit = "/HPF", NormalRange = "Nil", DefaultVal = "NIL" },
                new() { ParamCode = "P_120_17", ParamName = "Crystals", Unit = "/HPF", NormalRange = "Nil", DefaultVal = "NIL" },
                new() { ParamCode = "P_120_18", ParamName = "Bacteria", Unit = "/HPF", NormalRange = "Nil", DefaultVal = "NIL" },
                new() { ParamCode = "P_120_19", ParamName = "Lipid Drops", Unit = "/HPF", NormalRange = "Nil", DefaultVal = "NIL" },
                new() { ParamCode = "P_120_20", ParamName = "Trichomonas", Unit = "/HPF", NormalRange = "Nil", DefaultVal = "NIL" }
            });

            // Test 121: Glucose Tolerance Test (GTT)
            string gttInterp = "NOTE:\n" +
                               "DIAGNOSTIC CRITERIA (ADA Guidelines):\n" +
                               "• Fasting Blood Glucose:\n" +
                               "    Normal: < 100 mg/dl\n" +
                               "    Impaired Fasting Glucose: 100 - 125 mg/dl\n" +
                               "    Diabetes Mellitus: >= 126 mg/dl\n" +
                               "• 2 Hours Post 75g Glucose Intake:\n" +
                               "    Normal: < 140 mg/dl\n" +
                               "    Impaired Glucose Tolerance: 140 - 199 mg/dl\n" +
                               "    Diabetes Mellitus: >= 200 mg/dl";

            AddMulti("121", "121 GLUCOSE TOLERANCE TEST (GTT)", "Clinical Biochemistry", 800, new List<TestParameter>
            {
                new() { ParamCode = "P_121_1", ParamName = "Blood Glucose Fasting", Unit = "mg/dl", NormalRange = "60-100", DefaultVal = "75", Interpretation = gttInterp },
                new() { ParamCode = "P_121_2", ParamName = "30 Min After 75gm of Glucose Intake", Unit = "mg/dl", DefaultVal = "106" },
                new() { ParamCode = "P_121_3", ParamName = "60 Min After 75gm of Glucose Intake", Unit = "mg/dl", DefaultVal = "126" },
                new() { ParamCode = "P_121_4", ParamName = "90 Min After 75gm of Glucose Intake", Unit = "mg/dl", DefaultVal = "138" },
                new() { ParamCode = "P_121_5", ParamName = "120 Min After 75gm of Glucose Intake", Unit = "mg/dl", NormalRange = "100-140", DefaultVal = "141" },
                new() { ParamCode = "P_121_6", ParamName = "Conclusion", DefaultVal = "NORMAL" }
            });

            // Test 122: Viral Hepatitis Report (HBsAg by ELISA)
            string elisaInterp = "NOTE:- This test is performed on completely automated and latest ELISA instrument.";
            AddMulti("122", "122 VIRAL HEPATITIS REPORT (HBsAg ELISA)", "Serology", 1200, new List<TestParameter>
            {
                new() { ParamCode = "P_122_1", ParamName = "Hepatitis B Surface Antigen", NormalRange = "Non-Reactive", DefaultVal = "NON-REACTIVE.", Interpretation = elisaInterp },
                new() { ParamCode = "P_122_2", ParamName = "Cut Off Value", DefaultVal = "0.105" },
                new() { ParamCode = "P_122_3", ParamName = "Patient's Index Value", NormalRange = "< Cut Off", DefaultVal = "0.056" }
            });

            // Test 123: Viral Screening Profile (HBsAg, HCV, HIV Trio)
            string viralProfileInterp = "ADV: HCV positive cases should be confirmed by ELISA and PCR.\n     HIV positive cases should be confirmed by ELISA.";
            AddMulti("123", "123 VIRAL SCREENING PROFILE", "Serology", 1200, new List<TestParameter>
            {
                new() { ParamCode = "P_123_1", ParamName = "HBsAg (Screening)", NormalRange = "Negative", DefaultVal = "NEGATIVE.", Interpretation = viralProfileInterp },
                new() { ParamCode = "P_123_2", ParamName = "Anti-HCV Antibodies", NormalRange = "Negative", DefaultVal = "NEGATIVE." },
                new() { ParamCode = "P_123_3", ParamName = "HIV (AIDS)", NormalRange = "Negative", DefaultVal = "NEGATIVE." }
            });

            // Test 124: Troponin I (Trop-I)
            AddMulti("124", "124 TROPONIN I (TROP-I)", "Clinical Biochemistry", 600, new List<TestParameter>
            {
                new() { ParamCode = "P_124_1", ParamName = "Troponin I (Trop-I)", NormalRange = "Negative", DefaultVal = "Negative" }
            });

            // Test 125: Stool for H. Pylori Antigen
            AddMulti("125", "125 STOOL FOR H.PYLORI ANTIGEN", "Clinical Pathology", 500, new List<TestParameter>
            {
                new() { ParamCode = "P_125_1", ParamName = "H. Pylori Antigen (Stool)", NormalRange = "Negative", DefaultVal = "Negative" }
            });

            return list;
        }
    }
}