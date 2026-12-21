using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Models;

namespace PathoLabProCSharp.Services
{
    public class PatientDirectoryItem
    {
        public Patient Patient { get; set; } = null!;
        public int Id => Patient.Id;
        public string PatientNo => Patient.PatientNo;
        public string Name => Patient.Name;
        public string Cnic => Patient.Cnic;
        public string Phone => Patient.Phone;
        public string Age => Patient.Age;
        public string Gender => Patient.Gender;
        public string? MrNo => Patient.MrNo;
        public string? RelationName => Patient.RelationName;

        public int TotalOrders { get; set; }
        public int PendingOrders { get; set; }
        public int CompletedOrders { get; set; }

        public bool HasPending => PendingOrders > 0;
        public bool HasCompletedOnly => PendingOrders == 0 && CompletedOrders > 0;

        public string RecordButtonBg
        {
            get
            {
                if (HasPending) return "#D97706";     // Warm Amber 600
                if (HasCompletedOnly) return "#16A34A"; // Emerald Green 600
                return "#4F46E5";                     // Standard Indigo 600
            }
        }

        public string InnerBadgeBg
        {
            get
            {
                if (HasPending) return "#FEF3C7";     // Amber soft pill
                if (HasCompletedOnly) return "#DCFCE7"; // Emerald soft pill
                return "Transparent";
            }
        }

        public string InnerBadgeFg
        {
            get
            {
                if (HasPending) return "#92400E";     // Dark amber text
                if (HasCompletedOnly) return "#166534"; // Dark emerald text
                return "Transparent";
            }
        }

        public string InnerBadgeText
        {
            get
            {
                if (HasPending) return "⏳";
                if (HasCompletedOnly) return "✅";
                return "";
            }
        }

        public System.Windows.Visibility InnerBadgeVisibility =>
            (HasPending || HasCompletedOnly) ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;

        public string RecordButtonToolTip
        {
            get
            {
                if (HasPending)
                    return $"{PendingOrders} pending order(s) awaiting result values. Click to open and enter results.";
                if (HasCompletedOnly)
                    return $"All {CompletedOrders} order(s) completed and ready. Click to view history & clinical reports.";
                return "No test orders booked yet for this patient.";
            }
        }
    }

    public class PatientService
    {
        public List<Patient> GetPatients(string searchTerm = "")
        {
            using var db = new PathoLabDbContext();
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return db.Patients.OrderByDescending(p => p.Id).ToList();
            }

            string term = searchTerm.Trim().ToLower();
            return db.Patients
                .Where(p => p.Name.ToLower().Contains(term) ||
                            p.PatientNo.ToLower().Contains(term) ||
                            p.Phone.ToLower().Contains(term) ||
                            p.Cnic.ToLower().Contains(term))
                .OrderByDescending(p => p.Id)
                .ToList();
        }

        public List<PatientDirectoryItem> GetPatientDirectoryItems(string searchTerm = "")
        {
            using var db = new PathoLabDbContext();
            var patients = GetPatients(searchTerm);

            if (!patients.Any())
                return new List<PatientDirectoryItem>();

            var patientIds = patients.Select(p => p.Id).ToList();

            var orders = db.TestOrders
                .Include(o => o.Results)
                .Where(o => patientIds.Contains(o.PatientId))
                .ToList();

            var ordersByPatient = orders.GroupBy(o => o.PatientId).ToDictionary(g => g.Key, g => g.ToList());

            var items = new List<PatientDirectoryItem>();

            foreach (var patient in patients)
            {
                int pendingCount = 0;
                int completedCount = 0;

                if (ordersByPatient.TryGetValue(patient.Id, out var patientOrders))
                {
                    foreach (var o in patientOrders)
                    {
                        bool hasValues = o.Results.Any(r => !string.IsNullOrWhiteSpace(r.ResultValue));
                        bool allHaveValues = o.Results.Any() && o.Results.All(r => !string.IsNullOrWhiteSpace(r.ResultValue));

                        bool isPending = string.IsNullOrWhiteSpace(o.ReportDate)
                            || o.ReportDate.Equals("Pending", StringComparison.OrdinalIgnoreCase)
                            || (!hasValues && o.ReportDate == o.SamplingDate)
                            || !allHaveValues;

                        if (isPending)
                        {
                            pendingCount++;
                        }
                        else
                        {
                            completedCount++;
                        }
                    }
                }

                items.Add(new PatientDirectoryItem
                {
                    Patient = patient,
                    TotalOrders = (patientOrders?.Count) ?? 0,
                    PendingOrders = pendingCount,
                    CompletedOrders = completedCount
                });
            }

            return items;
        }

        public (bool success, string message, Patient? patient) RegisterPatient(
            string patientNo, string name, string? cnic, string? phone, string age, string gender, string? mrNo, string? relationName)
        {
            // Mandatory Field Validation
            if (string.IsNullOrWhiteSpace(patientNo) ||
                string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(age))
            {
                return (false, "Mandatory fields missing! Please provide Patient ID, Name, and Age.", null);
            }

            // Name Validation: Letters, spaces, '.' and '/' allowed, max 35 chars
            string cleanName = name.Trim();
            if (cleanName.Length < 2 || cleanName.Length > 35)
            {
                return (false, "Invalid Name! Name must be between 2 and 35 characters.", null);
            }
            if (!System.Text.RegularExpressions.Regex.IsMatch(cleanName, @"^[a-zA-Z\s./]+$"))
            {
                return (false, "Invalid Name! Only alphabetic letters, spaces, periods (.), and slashes (/) are allowed (e.g. Mr., S/O, D/O). Numbers are not permitted.", null);
            }

            // Relation Validation: Letters, spaces, '.' and '/' allowed, max 35 chars
            string? cleanRelation = relationName?.Trim();
            if (!string.IsNullOrWhiteSpace(cleanRelation) && cleanRelation != "-")
            {
                if (cleanRelation.Length > 35)
                {
                    return (false, "Invalid Guardian/Relation! Must be maximum 35 characters.", null);
                }
                if (!System.Text.RegularExpressions.Regex.IsMatch(cleanRelation, @"^[a-zA-Z\s./]+$"))
                {
                    return (false, "Invalid Guardian/Relation! Only alphabetic letters, spaces, periods (.), and slashes (/) are allowed. Numbers are not permitted.", null);
                }
            }

            // CNIC Validation: Optional. If entered, must be 13 digits formatted as XXXXX-XXXXXXX-X
            string formattedCnic = "-";
            string rawCnic = (cnic ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(rawCnic) && rawCnic != "-")
            {
                string cleanCnicDigits = new string(rawCnic.Where(char.IsDigit).ToArray());
                if (cleanCnicDigits.Length != 13 || rawCnic.Any(c => !char.IsDigit(c) && c != '-'))
                {
                    return (false, "Invalid CNIC! If provided, CNIC must contain exactly 13 numeric digits formatted as XXXXX-XXXXXXX-X (e.g. 35202-1234567-1). Letters are not allowed.", null);
                }
                formattedCnic = $"{cleanCnicDigits.Substring(0, 5)}-{cleanCnicDigits.Substring(5, 7)}-{cleanCnicDigits.Substring(12, 1)}";
            }

            // Phone Number Validation: Optional. If entered, must be 11 digits formatted as XXXX-XXXXXXX
            string formattedPhone = "-";
            string rawPhone = (phone ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(rawPhone) && rawPhone != "-")
            {
                string cleanPhoneDigits = new string(rawPhone.Where(char.IsDigit).ToArray());
                if (cleanPhoneDigits.Length != 11 || rawPhone.Any(c => !char.IsDigit(c) && c != '-'))
                {
                    return (false, "Invalid Phone Number! If provided, mobile number must contain exactly 11 numeric digits formatted as XXXX-XXXXXXX (e.g. 0300-1234567). Letters are not allowed.", null);
                }
                formattedPhone = $"{cleanPhoneDigits.Substring(0, 4)}-{cleanPhoneDigits.Substring(4)}";
            }

            // Age Validation: Can contain digits and unit characters (e.g. 25 Y, 6 Months, 15 Days) up to 15 chars
            string cleanAge = age.Trim();
            if (string.IsNullOrWhiteSpace(cleanAge) || cleanAge.Length > 15)
            {
                return (false, "Invalid Age! Please enter a valid age up to 15 characters (e.g. 25 Y, 6 Months, 15 Days).", null);
            }

            // MR No: max 15 chars
            string? cleanMrNo = mrNo?.Trim();
            if (!string.IsNullOrWhiteSpace(cleanMrNo) && cleanMrNo.Length > 15)
            {
                cleanMrNo = cleanMrNo.Substring(0, 15);
            }

            using var db = new PathoLabDbContext();
            if (db.Patients.Any(p => p.PatientNo == patientNo))
            {
                return (false, $"Patient ID '{patientNo}' already exists.", null);
            }

            var patient = new Patient
            {
                PatientNo = patientNo,
                Name = cleanName,
                Cnic = formattedCnic,
                Phone = formattedPhone,
                Age = cleanAge,
                Gender = gender,
                MrNo = cleanMrNo,
                RelationName = cleanRelation,
                CreatedAt = DateTime.UtcNow
            };

            db.Patients.Add(patient);
            db.SaveChanges();

            return (true, $"Patient '{patient.Name}' registered successfully with ID: {patient.PatientNo}.", patient);
        }

        public string GenerateNewPatientId()
        {
            using var db = new PathoLabDbContext();
            var patientNos = db.Patients
                .Select(p => p.PatientNo)
                .ToList();

            long maxId = 1000;
            foreach (var no in patientNos)
            {
                if (long.TryParse(no, out long parsed) && parsed > maxId)
                {
                    maxId = parsed;
                }
            }
            return (maxId + 1).ToString();
        }

        public (bool success, string message) DeletePatient(int patientId)
        {
            try
            {
                using var db = new PathoLabDbContext();
                var patient = db.Patients.FirstOrDefault(p => p.Id == patientId);
                if (patient == null)
                {
                    return (false, "Patient not found.");
                }

                // Delete associated test orders and their test results
                var orders = db.TestOrders.Where(o => o.PatientId == patientId).ToList();
                if (orders.Count > 0)
                {
                    var orderIds = orders.Select(o => o.Id).ToList();
                    var results = db.TestResults.Where(r => orderIds.Contains(r.OrderId)).ToList();
                    if (results.Count > 0)
                    {
                        db.TestResults.RemoveRange(results);
                    }
                    db.TestOrders.RemoveRange(orders);
                }

                db.Patients.Remove(patient);
                db.SaveChanges();

                return (true, $"Patient '{patient.Name}' (ID: {patient.PatientNo}) deleted successfully.");
            }
            catch (Exception ex)
            {
                return (false, $"Error deleting patient: {ex.Message}");
            }
        }
    }
}
