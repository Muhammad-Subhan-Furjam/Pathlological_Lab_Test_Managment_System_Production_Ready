using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PathoLabProCSharp.Models
{
    [Table("parameter_custom_options")]
    public class ParameterCustomOption
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(150)]
        public string ParamName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string CustomValue { get; set; } = string.Empty;
    }

    [Table("parameter_hidden_options")]
    public class ParameterHiddenOption
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(150)]
        public string ParamName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string HiddenValue { get; set; } = string.Empty;
    }
}
