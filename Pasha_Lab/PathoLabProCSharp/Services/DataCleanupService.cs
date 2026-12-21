using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Models;

namespace PathoLabProCSharp.Services
{
    public class DataCleanupPreview
    {
        public DateTime CutoffDate { get; set; }
        public int OrdersToDeleteCount { get; set; }
        public int ResultsToDeleteCount { get; set; }
        public int OrphanedPatientsCount { get; set; }
        public int RetainedOrdersCount { get; set; }
        public int RetainedPatientsCount { get; set; }
        public List<CleanupOrderPreviewItem> OrdersPreview { get; set; } = new();
    }

    public class CleanupOrderPreviewItem
    {
        public int OrderId { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public string PatientNo { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string SamplingDate { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public double NetTotal { get; set; }
    }

    public class DataCleanupService
    {
        public DataCleanupPreview PreviewCleanup(DateTime cutoffDate, bool includeOrphanedPatients)
        {
            using var db = new PathoLabDbContext();
            // End of cutoff date: anything before midnight of the next day
            DateTime cutoffEndOfDay = cutoffDate.Date.AddDays(1);

            var ordersToDelete = db.TestOrders
                .Include(o => o.Patient)
                .Where(o => o.CreatedAt < cutoffEndOfDay)
                .OrderByDescending(o => o.CreatedAt)
                .ToList();

            var orderIds = ordersToDelete.Select(o => o.Id).ToList();

            int resultsCount = 0;
            if (orderIds.Count > 0)
            {
                resultsCount = db.TestResults.Count(r => orderIds.Contains(r.OrderId));
            }

            int retainedOrders = db.TestOrders.Count(o => o.CreatedAt >= cutoffEndOfDay);

            int orphanedCount = 0;
            if (includeOrphanedPatients)
            {
                var retainedPatientIds = db.TestOrders
                    .Where(o => o.CreatedAt >= cutoffEndOfDay)
                    .Select(o => o.PatientId)
                    .Distinct()
                    .ToHashSet();

                orphanedCount = db.Patients
                    .Where(p => p.CreatedAt < cutoffEndOfDay && !retainedPatientIds.Contains(p.Id))
                    .Count();
            }

            int totalPatients = db.Patients.Count();
            int retainedPatients = Math.Max(0, totalPatients - orphanedCount);

            return new DataCleanupPreview
            {
                CutoffDate = cutoffDate.Date,
                OrdersToDeleteCount = ordersToDelete.Count,
                ResultsToDeleteCount = resultsCount,
                OrphanedPatientsCount = orphanedCount,
                RetainedOrdersCount = retainedOrders,
                RetainedPatientsCount = retainedPatients,
                OrdersPreview = ordersToDelete.Take(100).Select(o => new CleanupOrderPreviewItem
                {
                    OrderId = o.Id,
                    OrderNo = o.OrderNo,
                    PatientNo = o.Patient?.PatientNo ?? "-",
                    PatientName = o.Patient?.Name ?? "Unknown",
                    SamplingDate = o.SamplingDate ?? "-",
                    CreatedAt = o.CreatedAt,
                    NetTotal = o.NetTotal
                }).ToList()
            };
        }

        public (bool success, string message, int deletedOrders, int deletedResults, int deletedPatients)
            DeleteHistoricalData(DateTime cutoffDate, bool deleteOrphanedPatients)
        {
            if (!AuthService.IsAdmin)
            {
                return (false, "Permission denied: Only Administrator can delete historical laboratory data.", 0, 0, 0);
            }

            try
            {
                using var db = new PathoLabDbContext();
                using var transaction = db.Database.BeginTransaction();

                DateTime cutoffEndOfDay = cutoffDate.Date.AddDays(1);

                var ordersToDelete = db.TestOrders
                    .Where(o => o.CreatedAt < cutoffEndOfDay)
                    .ToList();

                int deletedOrders = ordersToDelete.Count;
                int deletedResults = 0;
                int deletedPatients = 0;

                if (ordersToDelete.Count > 0)
                {
                    var orderIds = ordersToDelete.Select(o => o.Id).ToList();

                    // 1. Remove test results for these orders
                    var resultsToDelete = db.TestResults
                        .Where(r => orderIds.Contains(r.OrderId))
                        .ToList();

                    deletedResults = resultsToDelete.Count;
                    if (resultsToDelete.Count > 0)
                    {
                        db.TestResults.RemoveRange(resultsToDelete);
                    }

                    // 2. Remove test orders
                    db.TestOrders.RemoveRange(ordersToDelete);
                    db.SaveChanges();
                }

                // 3. Remove orphaned patients if requested
                if (deleteOrphanedPatients)
                {
                    var retainedOrderPatientIds = db.TestOrders
                        .Select(o => o.PatientId)
                        .Distinct()
                        .ToHashSet();

                    var orphanedPatients = db.Patients
                        .Where(p => p.CreatedAt < cutoffEndOfDay && !retainedOrderPatientIds.Contains(p.Id))
                        .ToList();

                    deletedPatients = orphanedPatients.Count;
                    if (orphanedPatients.Count > 0)
                    {
                        db.Patients.RemoveRange(orphanedPatients);
                        db.SaveChanges();
                    }
                }

                transaction.Commit();

                return (true,
                    $"Historical data cleanup completed successfully!\n\n• Test Orders Deleted: {deletedOrders}\n• Test Results Deleted: {deletedResults}\n• Orphaned Patients Cleaned: {deletedPatients}\n• Cutoff Date: {cutoffDate:dd-MMM-yyyy}\n\nAll test templates, laboratory settings, user credentials, and newer operational data remain safe and intact.",
                    deletedOrders, deletedResults, deletedPatients);
            }
            catch (Exception ex)
            {
                return (false, $"Error while deleting historical data: {ex.Message}", 0, 0, 0);
            }
        }
    }
}
