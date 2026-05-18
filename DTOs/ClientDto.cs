namespace CRMKode.DTOs
{
    public class ClientDto
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? Inn { get; set; }
        public string? Kpp { get; set; }
        public string? LegalAddress { get; set; }
        public string? ActualAddress { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Website { get; set; }
        public string? ContactPersonsJson { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Source { get; set; } = string.Empty;
        public string? Comment { get; set; }
        public int DealsCount { get; set; }
    }

    public class CreateClientDto
    {
        public int Type { get; set; } // 0 - LegalEntity, 1 - PhysicalEntity
        public string FullName { get; set; } = string.Empty;
        public string? Inn { get; set; }
        public string? Kpp { get; set; }
        public string? LegalAddress { get; set; }
        public string? ActualAddress { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Website { get; set; }
        public string? ContactPersonsJson { get; set; }
        public string? Comment { get; set; }
    }

    public class UpdateClientDto
    {
        public int Type { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Inn { get; set; }
        public string? Kpp { get; set; }
        public string? LegalAddress { get; set; }
        public string? ActualAddress { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Website { get; set; }
        public string? ContactPersonsJson { get; set; }
        public string? Comment { get; set; }
    }
}