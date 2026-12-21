using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PathoLabProCSharp.Models
{
    [Table("test_orders")]
    public class TestOrder
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string OrderNo { get; set; } = string.Empty;

        public int PatientId { get; set; }

        public string? TrId { get; set; }

        public string? TrNo { get; set; }

        public string? CollectionTime { get; set; }

        public string? ReportingTime { get; set; }

        public string? SamplingDate { get; set; } // Mandatory Sampling Date

        public string? ReportDate { get; set; }   // Mandatory Report Date

        public string? RegisteredAt { get; set; }

        public string? ReferredBy { get; set; } = "Self";

        public string? Remarks { get; set; }

        public double Subtotal { get; set; } = 0.0;

        public double Discount { get; set; } = 0.0;

        public double NetTotal { get; set; } = 0.0;

        public double PaidAmount { get; set; } = 0.0;

        public double BalanceDue { get; set; } = 0.0;

        public string Status { get; set; } = "Completed";

        public string? CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("PatientId")]
        public Patient? Patient { get; set; }

        public List<TestResult> Results { get; set; } = new();
    }

    [Table("test_results")]
    public class TestResult
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int OrderId { get; set; }

        public int TemplateId { get; set; }

        public int? ParamId { get; set; }

        [Required]
        [MaxLength(150)]
        public string ParamName { get; set; } = string.Empty;

        public string? ResultValue { get; set; }

        public string? Unit { get; set; }

        public string? NormalRange { get; set; }

        public string Flag { get; set; } = "Normal"; // "Normal", "Low", "High", "Positive"

        public string? Side { get; set; }

        public string? ExtraJson { get; set; }

        [ForeignKey("OrderId")]
        public TestOrder? Order { get; set; }
    }
}
