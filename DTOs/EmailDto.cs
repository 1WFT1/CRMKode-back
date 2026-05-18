namespace CRMKode.DTOs
{
    public class EmailMessageDto
    {
        public int Id { get; set; }
        public string MessageId { get; set; } = string.Empty;
        public int? DealId { get; set; }
        public int? ClientId { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public string Direction { get; set; } = string.Empty;
        public string FromAddress { get; set; } = string.Empty;
        public string ToAddress { get; set; } = string.Empty;
        public string? Subject { get; set; }
        public string? BodyPlainText { get; set; }
        public DateTime SentAt { get; set; }
        public string ProcessingStatus { get; set; } = string.Empty;
    }

    public class EmailSettingsDto
    {
        public string ImapServer { get; set; } = string.Empty;
        public int ImapPort { get; set; }
        public string SmtpServer { get; set; } = string.Empty;
        public int SmtpPort { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public int CheckIntervalMinutes { get; set; } = 5;
        public int LeadDistributionRule { get; set; } // 0 - RoundRobin, 1 - ByDomain, 2 - Manual
    }

    public class SendEmailDto
    {
        public int DealId { get; set; }
        public string To { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public List<int>? DocumentIds { get; set; }
    }
}