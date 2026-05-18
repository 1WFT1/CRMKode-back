using System.ComponentModel.DataAnnotations;

namespace CRMKode.Models
{
    public class FollowUpTask
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int DealId { get; set; }

        public Deal? Deal { get; set; }

        [Required]
        [MaxLength(100)]
        public string ActionType { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public DateTime DueDate { get; set; }

        [Required]
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;

        [Required]
        public FollowUpTaskStatus Status { get; set; } = FollowUpTaskStatus.Pending;

        public DateTime? CompletedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public int CreatedByUserId { get; set; }

        public User? CreatedByUser { get; set; }

        [Required]
        public int AssignedToUserId { get; set; }

        public User? AssignedToUser { get; set; }
    }

    public enum TaskPriority
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Critical = 3
    }

    public enum FollowUpTaskStatus
    {
        Pending = 0,     // Ожидает выполнения
        Completed = 1,   // Выполнена
        Overdue = 2,     // Просрочена
        Canceled = 3     // Отменена
    }
}