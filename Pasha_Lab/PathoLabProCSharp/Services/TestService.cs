using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Models;

namespace PathoLabProCSharp.Services
{
    public class TestService
    {
        public const int MaxMemoryItems = 10;
        public const string MemoryKeyParameterName = "__MEM_PARAMETER_NAME__";
        public const string MemoryKeyNormalRange = "__MEM_NORMAL_RANGE__";
        public const string MemoryKeyUnit = "__MEM_UNIT__";
        public const string MemoryKeyFlag = "__MEM_FLAG__";

        public List<TestTemplate> GetAllTemplates()
        {
            using var db = new PathoLabDbContext();
            var list = db.TestTemplates
                .Include(t => t.Parameters.OrderBy(p => p.ParamOrder))
                .ToList();

            foreach (var t in list)
            {
                t.Parameters = t.Parameters.OrderBy(p => p.ParamOrder).ThenBy(p => p.Id).ToList();
            }

            return list
                .OrderBy(t => ExtractTestNumber(t.TestName, t.TestCode))
                .ThenBy(t => t.TestName)
                .ToList();
        }

        public static int ExtractTestNumber(string name, string code)
        {
            if (int.TryParse(code?.Trim(), out int c))
                return c;
            var match = System.Text.RegularExpressions.Regex.Match(name ?? "", @"^\s*(\d+)");
            if (match.Success && int.TryParse(match.Groups[1].Value, out int n))
                return n;
            return int.MaxValue;
        }

        public TestTemplate? GetTemplateById(int id)
        {
            using var db = new PathoLabDbContext();
            var template = db.TestTemplates
                .Include(t => t.Parameters.OrderBy(p => p.ParamOrder))
                .FirstOrDefault(t => t.Id == id);
            if (template != null)
            {
                template.Parameters = template.Parameters.OrderBy(p => p.ParamOrder).ThenBy(p => p.Id).ToList();
            }
            return template;
        }

        public (bool success, string message) SaveTemplate(TestTemplate template, List<TestParameter> parameters)
        {
            using var db = new PathoLabDbContext();
            
            if (template.Id > 0)
            {
                var existing = db.TestTemplates.Include(t => t.Parameters).FirstOrDefault(t => t.Id == template.Id);
                if (existing != null)
                {
                    existing.TestCode = template.TestCode.Trim().ToUpper();
                    existing.TestName = template.TestName.Trim();
                    existing.Department = template.Department.Trim();
                    existing.Price = template.Price;
                    existing.Comments = template.Comments;

                    // Remove existing parameters and re-add updated parameters
                    db.TestParameters.RemoveRange(existing.Parameters);
                    
                    int order = 0;
                    foreach (var p in parameters)
                    {
                        existing.Parameters.Add(new TestParameter
                        {
                            ParamCode = p.ParamCode.Trim().ToUpper(),
                            ParamName = p.ParamName.Trim(),
                            NormalRange = p.NormalRange,
                            MinVal = p.MinVal,
                            MaxVal = p.MaxVal,
                            Unit = p.Unit,
                            DefaultVal = p.DefaultVal,
                            Interpretation = p.Interpretation,
                            ParamOrder = order++
                        });
                    }
                    db.SaveChanges();
                    return (true, $"Test Template '{existing.TestName}' and parameters updated successfully.");
                }
            }

            // Create New Template
            if (db.TestTemplates.Any(t => t.TestCode == template.TestCode.Trim().ToUpper()))
            {
                return (false, $"Test Code '{template.TestCode}' already exists.");
            }

            var newTemplate = new TestTemplate
            {
                TestCode = template.TestCode.Trim().ToUpper(),
                TestName = template.TestName.Trim(),
                Department = template.Department.Trim(),
                FormatType = template.FormatType ?? "standard",
                Price = template.Price,
                Comments = template.Comments,
                Disclaimer = "Electronically verified report. No signature(s) required."
            };

            int orderIdx = 0;
            foreach (var p in parameters)
            {
                newTemplate.Parameters.Add(new TestParameter
                {
                    ParamCode = p.ParamCode.Trim().ToUpper(),
                    ParamName = p.ParamName.Trim(),
                    NormalRange = p.NormalRange,
                    MinVal = p.MinVal,
                    MaxVal = p.MaxVal,
                    Unit = p.Unit,
                    DefaultVal = p.DefaultVal,
                    Interpretation = p.Interpretation,
                    ParamOrder = orderIdx++
                });
            }

            db.TestTemplates.Add(newTemplate);
            db.SaveChanges();
            return (true, $"Test Template '{newTemplate.TestName}' created successfully.");
        }

        public (bool success, string message) DeleteTemplate(int templateId)
        {
            try
            {
                using var db = new PathoLabDbContext();
                var template = db.TestTemplates.Include(t => t.Parameters).FirstOrDefault(t => t.Id == templateId);
                if (template != null)
                {
                    if (template.Parameters.Any())
                    {
                        db.TestParameters.RemoveRange(template.Parameters);
                    }
                    db.TestTemplates.Remove(template);
                    db.SaveChanges();
                    return (true, $"Test template '{template.TestName}' deleted successfully.");
                }
                return (false, "Test template not found.");
            }
            catch (Exception ex)
            {
                return (false, $"Cannot delete test template: {ex.Message}");
            }
        }

        public string CalculateFlag(string resultVal, double minVal = 0, double maxVal = 0, string paramName = "", string normalRange = "")
        {
            return ClinicalFlagEvaluator.EvaluateFlag(paramName, resultVal, normalRange, minVal, maxVal);
        }

        public TestOrder CreateOrder(
            int patientId,
            int templateId,
            string samplingDate,
            string reportDate,
            string referredBy,
            double price,
            double discount,
            double paidAmount,
            List<(TestParameter param, string val, string flag)> results,
            string operatorUsername)
        {
            var template = GetTemplateById(templateId) ?? new TestTemplate { Id = templateId, Price = price };
            return CreateMultiTestOrder(
                patientId,
                new List<(TestTemplate, List<(TestParameter, string, string)>)> { (template, results) },
                samplingDate,
                reportDate,
                referredBy,
                price,
                discount,
                paidAmount,
                operatorUsername);
        }

        public TestOrder CreateMultiTestOrder(
            int patientId,
            List<(TestTemplate template, List<(TestParameter param, string val, string flag)> parameters)> testData,
            string samplingDate,
            string reportDate,
            string referredBy,
            double subtotal,
            double discount,
            double paidAmount,
            string operatorUsername,
            Dictionary<int, string>? customAdviceNotes = null,
            string? remarks = null)
        {
            using var db = new PathoLabDbContext();
            
            double netTotal = Math.Max(0, subtotal - discount);
            double balance = Math.Max(0, netTotal - paidAmount);

            int nextSeq = (db.TestOrders.Any() ? db.TestOrders.Max(o => o.Id) : 0) + 1001;
            string orderNo = $"ORD-{nextSeq}";
            while (db.TestOrders.Any(o => o.OrderNo == orderNo))
            {
                nextSeq++;
                orderNo = $"ORD-{nextSeq}";
            }
            string trId = new Random().Next(2000000, 2999999).ToString();
            string trNo = $"TR-{nextSeq}";

            var order = new TestOrder
            {
                OrderNo = orderNo,
                PatientId = patientId,
                TrId = trId,
                TrNo = trNo,
                SamplingDate = samplingDate,
                ReportDate = reportDate,
                CollectionTime = samplingDate,
                ReportingTime = reportDate,
                ReferredBy = referredBy,
                Remarks = remarks,
                Subtotal = subtotal,
                Discount = discount,
                NetTotal = netTotal,
                PaidAmount = paidAmount,
                BalanceDue = balance,
                CreatedBy = operatorUsername,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var t in testData)
            {
                bool isFirst = true;
                foreach (var r in t.parameters)
                {
                    var res = new TestResult
                    {
                        TemplateId = t.template.Id,
                        ParamId = r.param.Id,
                        ParamName = r.param.ParamName,
                        ResultValue = r.val,
                        Unit = r.param.Unit,
                        NormalRange = r.param.NormalRange,
                        Flag = r.flag
                    };

                    if (isFirst && customAdviceNotes != null && customAdviceNotes.TryGetValue(t.template.Id, out var adviceJson))
                    {
                        res.ExtraJson = adviceJson;
                    }
                    isFirst = false;

                    order.Results.Add(res);
                }
            }

            db.TestOrders.Add(order);
            db.SaveChanges();

            return order;
        }

        public static List<string> GetCustomOptionsForParameter(string paramName)
        {
            if (string.IsNullOrWhiteSpace(paramName)) return new List<string>();
            string cleanParam = paramName.Trim();
            try
            {
                using var db = new PathoLabDbContext();
                return db.ParameterCustomOptions
                    .Where(o => o.ParamName == cleanParam)
                    .OrderByDescending(o => o.Id)
                    .Select(o => o.CustomValue)
                    .Take(MaxMemoryItems)
                    .ToList();
            }
            catch
            {
                return new List<string>();
            }
        }

        public static HashSet<string> GetHiddenOptionsForParameter(string paramName)
        {
            if (string.IsNullOrWhiteSpace(paramName)) return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using var db = new PathoLabDbContext();
                var list = db.ParameterHiddenOptions
                    .Where(o => o.ParamName == paramName.Trim())
                    .Select(o => o.HiddenValue)
                    .ToList();
                return new HashSet<string>(list, StringComparer.OrdinalIgnoreCase);
            }
            catch
            {
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }
        }

        public static bool HideOptionForParameter(string paramName, string value)
        {
            if (string.IsNullOrWhiteSpace(paramName) || string.IsNullOrWhiteSpace(value)) return false;
            string cleanParam = paramName.Trim();
            string cleanVal = value.Trim();
            try
            {
                using var db = new PathoLabDbContext();
                // 1. Remove from custom options if it was custom
                var customItems = db.ParameterCustomOptions
                    .Where(o => o.ParamName == cleanParam && o.CustomValue == cleanVal)
                    .ToList();
                if (customItems.Count > 0)
                {
                    db.ParameterCustomOptions.RemoveRange(customItems);
                }

                // 2. Add to hidden options so it never regenerates or reappears
                bool alreadyHidden = db.ParameterHiddenOptions.Any(o => o.ParamName == cleanParam && o.HiddenValue == cleanVal);
                if (!alreadyHidden)
                {
                    db.ParameterHiddenOptions.Add(new ParameterHiddenOption
                    {
                        ParamName = cleanParam,
                        HiddenValue = cleanVal
                    });
                }

                db.SaveChanges();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool SaveCustomOptionForParameter(string paramName, string customValue)
        {
            if (string.IsNullOrWhiteSpace(paramName) || string.IsNullOrWhiteSpace(customValue)) return false;
            string cleanParam = paramName.Trim();
            string cleanVal = customValue.Trim();
            if (cleanVal.Length > 100) cleanVal = cleanVal.Substring(0, 100);
            try
            {
                using var db = new PathoLabDbContext();
                // If it was previously hidden, un-hide it
                var hiddenItems = db.ParameterHiddenOptions
                    .Where(o => o.ParamName == cleanParam)
                    .ToList()
                    .Where(o => o.HiddenValue.Equals(cleanVal, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (hiddenItems.Count > 0)
                {
                    db.ParameterHiddenOptions.RemoveRange(hiddenItems);
                }

                // Remove existing match (case-insensitive) and re-insert so recency (Id DESC) stays accurate without duplicates
                var existingMatches = db.ParameterCustomOptions
                    .Where(o => o.ParamName == cleanParam)
                    .ToList()
                    .Where(o => o.CustomValue.Equals(cleanVal, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (existingMatches.Count > 0)
                {
                    db.ParameterCustomOptions.RemoveRange(existingMatches);
                    db.SaveChanges();
                }

                db.ParameterCustomOptions.Add(new ParameterCustomOption
                {
                    ParamName = cleanParam,
                    CustomValue = cleanVal
                });
                db.SaveChanges();

                // Enforce strictly 10 values in memory (keep 10 most recent)
                var allForKey = db.ParameterCustomOptions
                    .Where(o => o.ParamName == cleanParam)
                    .OrderByDescending(o => o.Id)
                    .ToList();
                if (allForKey.Count > MaxMemoryItems)
                {
                    db.ParameterCustomOptions.RemoveRange(allForKey.Skip(MaxMemoryItems));
                    db.SaveChanges();
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool DeleteCustomOptionForParameter(string paramName, string customValue)
        {
            return HideOptionForParameter(paramName, customValue);
        }
    }
}
