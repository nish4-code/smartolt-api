namespace VisorFtth.Domain.Tenants;

public enum UserRole
{
    IspAdmin = 1,
    SalesRep = 2,
    FieldTechnician = 3,
    NocOperator = 4
}

public sealed class Tenant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Subdomain { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int DefaultNapPortCapacity { get; set; } = 8;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class TenantIntegration
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public string SmartOltBaseUrl { get; set; } = string.Empty;
    public string EncryptedSmartOltApiKey { get; set; } = string.Empty;
    public string? EncryptedTelegramBotToken { get; set; }
    public string? TelegramChatId { get; set; }
    public string? WebhookUrl { get; set; }
    public bool UseLocalMock { get; set; } = true;
    public DateTime? LastSyncUtc { get; set; }
}
