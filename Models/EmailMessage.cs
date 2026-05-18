using System.ComponentModel.DataAnnotations;

namespace CRMKode.Models
{
    public class EmailMessage
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(255)]
        public string MessageId { get; set; } = string.Empty;

        public int? DealId { get; set; }

        public Deal? Deal { get; set; }

        public int? ClientId { get; set; }

        public Client? Client { get; set; }

        public EmailDirection Direction { get; set; } = EmailDirection.Incoming;

        [Required]
        [MaxLength(255)]
        public string FromAddress { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string ToAddress { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Subject { get; set; }

        public string? BodyPlainText { get; set; }

        public string? BodyHtml { get; set; }

        public DateTime SentAt { get; set; }

        public ProcessingStatus ProcessingStatus { get; set; } = ProcessingStatus.Pending;
    }

    public enum EmailDirection
    {
        Incoming = 0,
        Outgoing = 1
    }

    public enum ProcessingStatus
    {
        AutoProcessed = 0,
        Error = 1,
        Pending = 2
    }
}