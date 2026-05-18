using System.ComponentModel.DataAnnotations;

namespace CRMKode.Models
{
    public class Meeting
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int DealId { get; set; }

        public Deal? Deal { get; set; }

        [Required]
        [MaxLength(500)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public MeetingType Type { get; set; } = MeetingType.Offline;

        [Required]
        public DateTime StartTime { get; set; }

        [Required]
        public DateTime EndTime { get; set; }

        [MaxLength(500)]
        public string? Location { get; set; }

        [MaxLength(500)]
        public string? VideoLink { get; set; }

        public MeetingStatus Status { get; set; } = MeetingStatus.Scheduled;

        public string? Outcome { get; set; }

        public string? Comment { get; set; }
        public string? ReminderMinutesJson { get; set; }

        [Required]
        public int OrganizerId { get; set; }

        public User? Organizer { get; set; }

        public ICollection<MeetingParticipant> Participants { get; set; } = new List<MeetingParticipant>();
    }

    public enum MeetingType
    {
        Offline = 0,
        Online = 1,
        Call = 2
    }

    public enum MeetingStatus
    {
        Scheduled = 0,
        Completed = 1,
        Canceled = 2,
        Rescheduled = 3
    }
}