using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PathoLabProCSharp.Models
{
    [Table("lab_settings")]
    public class LabSettings
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string LabName { get; set; } = "Pasha Lab";

        public string? Subtitle { get; set; } = "Diagnostic & Pathology Research Center";

        public string? Phone { get; set; } = "0300-1234567 / 0321-7654321";

        public string? Address { get; set; } = "Pasha Medical Complex, Main Boulevard, Lahore";

        public string? ConsultantName { get; set; } = "Dr. Pasha";

        public string? ConsultantDegrees { get; set; } = "MBBS, M.Phil, FCPS (Consultant Pathologist)";

        public string? RegisteredAt { get; set; } = "Pasha_Lab_Main";

        public string? PoweredBy { get; set; } = "Pasha Lab Systems";

        public string? PostgresConnectionString { get; set; }
    }
}
