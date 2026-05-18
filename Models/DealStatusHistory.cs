using System.ComponentModel.DataAnnotations;

namespace CRMKode.Models
{
    public class DealStatusHistory
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int DealId { get; set; }

        public Deal? Deal { get; set; }

        public int? OldStatusId { get; set; }

        public Status? OldStatus { get; set; }

        [Required]
        public int NewStatusId { get; set; }

        public Status? NewStatus { get; set; }

        [Required]
        public int ChangedByUserId { get; set; }

        public User? ChangedByUser { get; set; }

        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(500)]
        public string? Comment { get; set; }
    }
}