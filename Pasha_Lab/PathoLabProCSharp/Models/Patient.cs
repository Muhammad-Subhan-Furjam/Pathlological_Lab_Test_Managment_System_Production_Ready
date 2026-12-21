using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PathoLabProCSharp.Models
{
    [Table("patients")]
    public class Patient
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string PatientNo { get; set; } = string.Empty; // Patient ID

        public string? MrNo { get; set; }

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty; // Mandatory Full Name

        [Required]
        [MaxLength(100)]
        public string Phone { get; set; } = string.Empty; // Mandatory Phone

        [Required]
        [MaxLength(30)]
        public string Cnic { get; set; } = string.Empty; // Mandatory CNIC

        [Required]
        [MaxLength(30)]
        public string Age { get; set; } = string.Empty; // Mandatory Age

        [Required]
        [MaxLength(30)]
        public string Gender { get; set; } = "Male"; // Mandatory Gender

        public string? RelationType { get; set; }

        public string? RelationName { get; set; }

        public string? Address { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
