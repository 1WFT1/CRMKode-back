namespace CRMKode.DTOs
{
    public class StatusDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int OrderNumber { get; set; }
        public string ColorHex { get; set; } = string.Empty;
        public int? MaxDays { get; set; }
        public bool IsTerminal { get; set; }
        public bool IsSystem { get; set; }
    }

    public class CreateStatusDto
    {
        public string Name { get; set; } = string.Empty;
        public int OrderNumber { get; set; }
        public string ColorHex { get; set; } = "#808080";
        public int? MaxDays { get; set; }
        public bool IsTerminal { get; set; }
    }

    public class UpdateStatusDto
    {
        public string Name { get; set; } = string.Empty;
        public int OrderNumber { get; set; }
        public string ColorHex { get; set; } = string.Empty;
        public int? MaxDays { get; set; }
        public bool IsTerminal { get; set; }
    }
}