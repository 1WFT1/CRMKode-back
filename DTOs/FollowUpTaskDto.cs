namespace CRMKode.DTOs
{
    public class FollowUpTaskDto
    {
        public int Id { get; set; }
        public int DealId { get; set; }
        public string DealTitle { get; set; } = string.Empty;
        public string ClientName { get; set; } = string.Empty;
        public string ActionType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public string Priority { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime? CompletedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public int CreatedByUserId { get; set; }
        public string CreatedByUserName { get; set; } = string.Empty;
        public int AssignedToUserId { get; set; }
        public string AssignedToUserName { get; set; } = string.Empty;
        public bool IsOverdue { get; set; }
        public int DaysOverdue { get; set; }
    }

    public class CreateTaskDto
    {
        public int DealId { get; set; }
        public string ActionType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string DueDate { get; set; } = string.Empty; 
        public int Priority { get; set; }
        public int? AssignedToUserId { get; set; }
    }

    public class UpdateTaskDto
    {
        public string Description { get; set; } = string.Empty;
        public string DueDate { get; set; }
        public int Priority { get; set; }
        public int? AssignedToUserId { get; set; }
    }

    public class CompleteTaskDto
    {
        public string? Comment { get; set; }
    }
}