namespace CRMKode.DTOs
{
    public class MeetingDto
    {
        public int Id { get; set; }
        public int DealId { get; set; }
        public string DealTitle { get; set; } = string.Empty;
        public string ClientName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string? Location { get; set; }
        public string? VideoLink { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Outcome { get; set; }
        public string? Comment { get; set; }
        public List<int> ReminderMinutes { get; set; } = new List<int>();
        public int OrganizerId { get; set; }
        public string OrganizerName { get; set; } = string.Empty;
        public List<ParticipantDto> Participants { get; set; } = new List<ParticipantDto>();
    }

    public class ParticipantDto
    {
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public bool IsConfirmed { get; set; }
        public DateTime? ConfirmedAt { get; set; }
    }

    public class CreateMeetingDto
    {
        public int DealId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Type { get; set; } // 0 - Offline, 1 - Online, 2 - Call
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string? Location { get; set; }
        public string? VideoLink { get; set; }
        public List<int> ParticipantIds { get; set; } = new List<int>();
        public List<int> ReminderMinutes { get; set; } = new List<int>(); // [1440, 60, 15]
        public string? Comment { get; set; }
    }

    public class UpdateMeetingDto
    {
        public int DealId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Type { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string? Location { get; set; }
        public string? VideoLink { get; set; }
        public List<int> ParticipantIds { get; set; } = new List<int>();
        public string? Comment { get; set; }
        public List<int> ReminderMinutes { get; set; } = new List<int>();
        public string? Outcome { get; set; }
    }

    public class MeetingOutcomeDto
    {
        public string Outcome { get; set; } = string.Empty;
        public List<string>? FollowUpTasks { get; set; }
    }

    public class ConfirmMeetingDto
    {
        public bool IsConfirmed { get; set; }
    }
}