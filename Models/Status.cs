using System.ComponentModel.DataAnnotations;

namespace CRMKode.Models
{
    public class Status
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public int OrderNumber { get; set; }

        [Required]
        [RegularExpression("^#([A-Fa-f0-9]{6})$")]
        public string ColorHex { get; set; } = "#808080";

        public int? MaxDays { get; set; }

        public bool IsTerminal { get; set; } = false;

        public bool IsSystem { get; set; } = false;

        public ICollection<Deal> Deals { get; set; } = new List<Deal>();
        public ICollection<DealStatusHistory> StatusHistories { get; set; } = new List<DealStatusHistory>();
    }
}