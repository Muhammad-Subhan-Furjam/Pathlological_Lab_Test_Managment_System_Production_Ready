using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PathoLabProCSharp.Models
{
    [Table("test_templates")]
    public class TestTemplate
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string TestCode { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string TestName { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        public string Department { get; set; } = "Department of Chemical Pathology";

        [MaxLength(50)]
        public string FormatType { get; set; } = "standard";

        public double Price { get; set; } = 1500.0;

        public string? Comments { get; set; }

        public string? Disclaimer { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public List<TestParameter> Parameters { get; set; } = new();
    }

    [Table("test_parameters")]
    public class TestParameter : System.ComponentModel.INotifyPropertyChanged
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int TemplateId { get; set; }

        [Required]
        [MaxLength(50)]
        public string ParamCode { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        public string ParamName { get; set; } = string.Empty;

        public string? NormalRange { get; set; }

        public double MinVal { get; set; } = 0.0;

        public double MaxVal { get; set; } = 0.0;

        public string? Unit { get; set; }

        public string? DefaultVal { get; set; }

        private string? _interpretation;
        public string? Interpretation
        {
            get => _interpretation;
            set
            {
                if (_interpretation != value)
                {
                    _interpretation = value;
                    OnPropertyChanged(nameof(Interpretation));
                    OnPropertyChanged(nameof(HasInterpretation));
                }
            }
        }

        [NotMapped]
        public bool HasInterpretation => !string.IsNullOrWhiteSpace(Interpretation);

        private int _paramOrder = 0;
        public int ParamOrder
        {
            get => _paramOrder;
            set
            {
                if (_paramOrder != value)
                {
                    _paramOrder = value;
                    OnPropertyChanged(nameof(ParamOrder));
                    OnPropertyChanged(nameof(DisplayOrder));
                }
            }
        }

        [NotMapped]
        public int DisplayOrder => ParamOrder;

        [ForeignKey("TemplateId")]
        public TestTemplate? Template { get; set; }

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(propertyName));
        }
    }
}
