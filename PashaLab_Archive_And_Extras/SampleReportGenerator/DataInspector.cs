using System;
using System.IO;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Models;
using PathoLabProCSharp.Services;

namespace SampleReportGenerator
{
    public class DataInspector
    {
        public static void Run()
        {
            var templates = DbInitializer.GetClientTemplates();
            Console.WriteLine($"Total Templates from DbInitializer: {templates.Count}");

            var deptGroups = templates
                .GroupBy(t => string.IsNullOrWhiteSpace(t.Department) ? "OTHER" : t.Department.Trim().ToUpper())
                .OrderBy(g => g.Key);

            int totalTests = 0;
            foreach (var g in deptGroups)
            {
                Console.WriteLine($"\n=== {g.Key} ({g.Count()} Tests) ===");
                foreach (var t in g.OrderBy(x => PdfReportService.CleanTestName(x.TestName)))
                {
                    totalTests++;
                    string cleanName = PdfReportService.CleanTestName(t.TestName);
                    if (t.Parameters.Count == 1)
                    {
                        var p = t.Parameters[0];
                        Console.WriteLine($"  {t.TestCode,-4} | {cleanName,-30} | Rs. {t.Price,5} | Unit: {p.Unit ?? "-",-12} | Range: {p.NormalRange ?? "-"}");
                    }
                    else
                    {
                        Console.WriteLine($"  {t.TestCode,-4} | {cleanName,-30} | Rs. {t.Price,5} | [PANEL with {t.Parameters.Count} parameters]");
                        foreach (var p in t.Parameters)
                        {
                            Console.WriteLine($"       -> {p.ParamName,-28} | Unit: {p.Unit ?? "-",-10} | Range: {p.NormalRange ?? "-"}");
                        }
                    }
                }
            }
            Console.WriteLine($"\nTotal tests checked: {totalTests}");
        }
    }
}
