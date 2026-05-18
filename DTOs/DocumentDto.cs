namespace CRMKode.DTOs
{
    public class DocumentDto
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public int DealId { get; set; }
        public string DealTitle { get; set; } = string.Empty;
        public string DocumentNumber { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? ValidUntil { get; set; }
        public string Currency { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public string FilePath { get; set; } = string.Empty;
        public bool IsSent { get; set; }
        public DateTime? SentAt { get; set; }
        public string? Comment { get; set; }
    }

    public class GenerateDocumentDto
    {
        public int DealId { get; set; }
        public int Type { get; set; } // 0 - CommercialOffer, 1 - Invoice
        public List<ServiceItemDto> Items { get; set; } = new List<ServiceItemDto>();
        public DateTime? ValidUntil { get; set; }
        public string? Comment { get; set; }
    }

    public class ServiceItemDto
    {
        public string Name { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string Unit { get; set; } = "шт.";
        public decimal Price { get; set; }
        public decimal Total => Quantity * Price;
    }
}