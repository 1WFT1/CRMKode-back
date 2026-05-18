using System.ComponentModel.DataAnnotations;

namespace CRMKode.Models
{
    public class Document
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public DocumentType Type { get; set; }

        [Required]
        public int DealId { get; set; }

        public Deal? Deal { get; set; }

        [Required]
        [MaxLength(50)]
        public string DocumentNumber { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public DateTime? ValidUntil { get; set; }

        [MaxLength(3)]
        public string Currency { get; set; } = "RUB";

        public decimal TotalAmount { get; set; }

        [Required]
        [MaxLength(500)]
        public string FilePath { get; set; } = string.Empty;

        public bool IsSent { get; set; } = false;

        public DateTime? SentAt { get; set; }

        public string? Comment { get; set; }
    }

    public enum DocumentType
    {
        CommercialOffer = 0,
        Invoice = 1
    }
}