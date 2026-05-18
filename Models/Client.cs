using System.ComponentModel.DataAnnotations;

namespace CRMKode.Models
{
    public class Client
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public ClientType Type { get; set; } = ClientType.LegalEntity;

        [Required]
        [MaxLength(500)]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(12)]
        public string? Inn { get; set; }

        [MaxLength(9)]
        public string? Kpp { get; set; }

        [MaxLength(500)]
        public string? LegalAddress { get; set; }

        [MaxLength(500)]
        public string? ActualAddress { get; set; }

        [Phone]
        [MaxLength(50)]
        public string? Phone { get; set; }

        [EmailAddress]
        [MaxLength(255)]
        public string? Email { get; set; }

        [MaxLength(255)]
        public string? Website { get; set; }

        public string? ContactPersonsJson { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public ClientSource Source { get; set; } = ClientSource.Manual;

        public string? Comment { get; set; }

        public ICollection<Deal> Deals { get; set; } = new List<Deal>();
        public ICollection<EmailMessage> Emails { get; set; } = new List<EmailMessage>();
    }

    public enum ClientType
    {
        LegalEntity = 0,
        PhysicalEntity = 1
    }

    public enum ClientSource
    {
        FromEmail = 0,
        Manual = 1,
        Import = 2
    }
}