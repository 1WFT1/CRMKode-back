using System.ComponentModel.DataAnnotations;

namespace CRMKode.Models
{
    public class MeetingParticipant
    {
        [Required]
        public int MeetingId { get; set; }

        public Meeting? Meeting { get; set; }

        [Required]
        public int UserId { get; set; }

        public User? User { get; set; }

        public bool IsConfirmed { get; set; } = false;

        public DateTime? ConfirmedAt { get; set; }
    }
}