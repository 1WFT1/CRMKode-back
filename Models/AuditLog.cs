using System.ComponentModel.DataAnnotations;

namespace CRMKode.Models
{
    public class AuditLog
    {
        [Key]
        public int Id { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public int UserId { get; set; }

        public User? User { get; set; }

        [Required]
        [MaxLength(45)]
        public string IpAddress { get; set; } = string.Empty;

        [Required]
        public AuditActionType ActionType { get; set; }

        public int? ObjectId { get; set; }

        public ObjectType? ObjectType { get; set; }

        [Required]
        public string Description { get; set; } = string.Empty;

        public bool IsSuccess { get; set; } = true;

        public string? ErrorMessage { get; set; }
    }

    public enum AuditActionType
    {
        Login = 0,
        Logout = 1,
        CreateDeal = 2,
        EditDeal = 3,
        DeleteDeal = 4,
        ChangeDealStatus = 5,
        CreateMeeting = 6,
        CreateTask = 7,
        CompleteTask = 8,
        GenerateDocument = 9,
        SendEmail = 10,
        ExportReport = 11,
        ChangeSettings = 12,
        CreateUser = 13,
        EditUser = 14,
        BlockUser = 15,
        UpdateTask = 16
    }

    public enum ObjectType
    {
        Deal = 0,
        User = 1,
        Document = 2,
        Setting = 3,
        Client = 4,
        Meeting = 5,
        Task = 6
    }
}