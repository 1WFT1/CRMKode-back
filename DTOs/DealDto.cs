namespace CRMKode.DTOs
{
    public class DealDto
    {
        public int Id { get; set; }
        public string DealNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int ClientId { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public int ManagerId { get; set; }
        public string ManagerName { get; set; } = string.Empty;
        public int StatusId { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public string StatusColor { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public decimal? PlannedAmount { get; set; }
        public decimal? ActualAmount { get; set; }
        public string Currency { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;
        public DateTime? ClosedAt { get; set; }
        public string? LossReason { get; set; }
        public string? Comment { get; set; }
        public int DaysInCurrentStatus { get; set; }
    }

    public class CreateDealDto
    {
        public int ClientId { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal? PlannedAmount { get; set; }
        public int? ManagerId { get; set; }
        public string? Comment { get; set; }
    }

    public class UpdateDealDto
    {
        public string Title { get; set; } = string.Empty;
        public decimal? PlannedAmount { get; set; }
        public int? ManagerId { get; set; }
        public string? Comment { get; set; }
        public decimal? ActualAmount { get; set; }
    }

    public class ChangeDealStatusDto
    {
        public int NewStatusId { get; set; }
        public decimal? ActualAmount { get; set; }
        public string? LossReason { get; set; }
        public string? Comment { get; set; }
    }

    public class DealStatusHistoryDto
    {
        public int Id { get; set; }
        public int DealId { get; set; }
        public string? OldStatusName { get; set; }
        public string NewStatusName { get; set; } = string.Empty;
        public string ChangedByUserName { get; set; } = string.Empty;
        public DateTime ChangedAt { get; set; }
        public string? Comment { get; set; }
    }
}