namespace CRMKode.DTOs
{
    public class AuditLogDto
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string ActionType { get; set; } = string.Empty;
        public int? ObjectId { get; set; }
        public string? ObjectType { get; set; }
        public string Description { get; set; } = string.Empty;
        public bool IsSuccess { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class AuditLogFilterDto
    {
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public int? UserId { get; set; }
        public int? ActionType { get; set; }
        public int? ObjectId { get; set; }
        public int? ObjectType { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }
}