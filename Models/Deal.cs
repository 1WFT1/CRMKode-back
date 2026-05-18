using System.ComponentModel.DataAnnotations;

namespace CRMKode.Models
{
    public class Deal
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string DealNumber { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public int ClientId { get; set; }

        public Client? Client { get; set; }

        [Required]
        public int ManagerId { get; set; }

        public User? Manager { get; set; }

        [Required]
        public int StatusId { get; set; }

        public Status? Status { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public decimal? PlannedAmount { get; set; }

        public decimal? ActualAmount { get; set; }

        [MaxLength(3)]
        public string Currency { get; set; } = "RUB";

        public DealSource Source { get; set; } = DealSource.Manual;

        public DateTime? ClosedAt { get; set; }

        [MaxLength(500)]
        public string? LossReason { get; set; }

        public string? Comment { get; set; }

        public ICollection<Meeting> Meetings { get; set; } = new List<Meeting>();
        public ICollection<FollowUpTask> FollowUpTasks { get; set; } = new List<FollowUpTask>();
        public ICollection<Document> Documents { get; set; } = new List<Document>();
        public ICollection<EmailMessage> Emails { get; set; } = new List<EmailMessage>();
        public ICollection<DealStatusHistory> StatusHistories { get; set; } = new List<DealStatusHistory>();
    }

    public enum DealSource
    {
        FromEmail = 0,
        Manual = 1,
        Import = 2
    }
}