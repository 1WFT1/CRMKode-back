using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CRMKode.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? MiddleName { get; set; }

        [Required]
        [EmailAddress]
        [MaxLength(255)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [JsonIgnore]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public UserRole Role { get; set; } = UserRole.Manager;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? LastLoginAt { get; set; }

        public DateTime? LastPasswordChangeAt { get; set; }

        public ICollection<Deal> Deals { get; set; } = new List<Deal>();
        public ICollection<Meeting> OrganizedMeetings { get; set; } = new List<Meeting>();
        public ICollection<MeetingParticipant> MeetingParticipants { get; set; } = new List<MeetingParticipant>();
        public ICollection<FollowUpTask> AssignedTasks { get; set; } = new List<FollowUpTask>();
        public ICollection<FollowUpTask> CreatedTasks { get; set; } = new List<FollowUpTask>();
        public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
    }

    public enum UserRole
    {
        Manager = 0,
        HeadOfSales = 1,
        Admin = 2
    }
}