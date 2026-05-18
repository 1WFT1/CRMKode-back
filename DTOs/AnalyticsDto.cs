namespace CRMKode.DTOs
{
    public class FunnelDataDto
    {
        public List<FunnelStageDto> Stages { get; set; } = new List<FunnelStageDto>();
        public decimal TotalPipelineValue { get; set; }
    }

    public class FunnelStageDto
    {
        public int StatusId { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public string ColorHex { get; set; } = string.Empty;
        public int DealsCount { get; set; }
        public decimal TotalAmount { get; set; }
        public double? ConversionRate { get; set; }
        public int AverageDaysInStage { get; set; }
    }

    public class ManagerPerformanceDto
    {
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public int NewDealsCount { get; set; }
        public int WonDealsCount { get; set; }
        public int LostDealsCount { get; set; }
        public decimal WonDealsTotal { get; set; }
        public double ConversionRate { get; set; }
        public decimal AverageCheck { get; set; }
        public int CompletedTasksCount { get; set; }
        public int OverdueTasksCount { get; set; }
        public double TasksCompletionRate { get; set; }
    }

    public class ForecastDto
    {
        public decimal TotalForecast { get; set; }
        public List<ManagerForecastDto> ByManager { get; set; } = new List<ManagerForecastDto>();
        public List<HighRiskDealDto> HighRiskDeals { get; set; } = new List<HighRiskDealDto>();
    }

    public class ManagerForecastDto
    {
        public int ManagerId { get; set; }
        public string ManagerName { get; set; } = string.Empty;
        public decimal ForecastAmount { get; set; }
        public int DealsCount { get; set; }
    }

    public class HighRiskDealDto
    {
        public int DealId { get; set; }
        public string DealNumber { get; set; } = string.Empty;
        public string DealTitle { get; set; } = string.Empty;
        public string ClientName { get; set; } = string.Empty;
        public string ManagerName { get; set; } = string.Empty;
        public string StatusName { get; set; } = string.Empty;
        public int DaysInStatus { get; set; }
        public string RiskReason { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    public class StalledDealDto
    {
        public int DealId { get; set; }
        public string DealNumber { get; set; } = string.Empty;
        public string DealTitle { get; set; } = string.Empty;
        public string ClientName { get; set; } = string.Empty;
        public string ManagerName { get; set; } = string.Empty;
        public string StatusName { get; set; } = string.Empty;
        public int DaysInStatus { get; set; }
        public int ExceedingDays { get; set; }
        public string? LastAction { get; set; }
        public DateTime? LastActionDate { get; set; }
    }

    public class LossReasonReportDto
    {
        public string Reason { get; set; } = string.Empty;
        public int DealsCount { get; set; }
        public decimal LostAmount { get; set; }
        public double Percentage { get; set; }
    }

    public class AnalyticsFilterDto
    {
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public int? ManagerId { get; set; }
        public int? StatusId { get; set; }
    }
}