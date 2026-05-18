using System.ComponentModel.DataAnnotations;

namespace CRMKode.Models
{
    public class EmailSettings
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string ImapServer { get; set; } = string.Empty;

        public int ImapPort { get; set; } = 993;

        public string SmtpServer { get; set; } = string.Empty;

        public int SmtpPort { get; set; } = 587;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        public int CheckIntervalMinutes { get; set; } = 5;

        public int LeadDistributionRule { get; set; } = 0; // 0-RoundRobin, 1-ByDomain, 2-Manual
    }

    public class SystemSetting
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Key { get; set; } = string.Empty;

        public string Value { get; set; } = string.Empty;
    }
}