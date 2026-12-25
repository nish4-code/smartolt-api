using VisorFtth.Domain.Monitoring;
using VisorFtth.Domain.OpticalNetwork;
using VisorFtth.Domain.OutsidePlant;
using VisorFtth.Domain.Tenants;
using VisorFtth.Domain.Tickets;

namespace VisorFtth.Application.Common;

public interface ITenantContext
{
    Guid CurrentTenantId { get; }
    void SetTenant(Guid tenantId);
}

public interface IFtthRepository
{
    Task<Tenant?> GetTenantAsync(Guid tenantId, CancellationToken ct);
    Task<TenantIntegration?> GetTenantIntegrationAsync(Guid tenantId, CancellationToken ct);
    Task<IReadOnlyList<Tenant>> ListActiveTenantsAsync(CancellationToken ct);
    Task<User?> GetUserByEmailAcrossTenantsAsync(string normalizedEmail, CancellationToken ct);
    Task<User?> GetUserByIdAsync(Guid userId, CancellationToken ct);
    Task<IReadOnlyList<User>> ListTenantUsersAsync(CancellationToken ct);
    Task AddUserAsync(User user, CancellationToken ct);
    Task UpdateUserAsync(User user, CancellationToken ct);
    Task<IReadOnlyList<SupportTicket>> ListTicketsAsync(
        TicketStatus? status,
        Guid? assignedToUserId,
        string? search,
        CancellationToken ct);
    Task<SupportTicket?> GetTicketByIdAsync(Guid ticketId, CancellationToken ct);
    Task<int> CountTenantTicketsAsync(CancellationToken ct);
    Task AddTicketAsync(SupportTicket ticket, CancellationToken ct);
    Task UpdateTicketAsync(SupportTicket ticket, CancellationToken ct);
    Task<IReadOnlyList<TicketPhoto>> ListTicketPhotosAsync(Guid ticketId, CancellationToken ct);
    Task<Dictionary<Guid, int>> CountPhotosByTicketIdsAsync(IReadOnlyList<Guid> ticketIds, CancellationToken ct);
    Task<int> CountTicketPhotosAsync(Guid ticketId, CancellationToken ct);
    Task<TicketPhoto?> GetTicketPhotoByIdAsync(Guid photoId, CancellationToken ct);
    Task AddTicketPhotoAsync(TicketPhoto photo, CancellationToken ct);
    Task DeleteTicketPhotoAsync(TicketPhoto photo, CancellationToken ct);
    Task UpdateTenantAsync(Tenant tenant, CancellationToken ct);
    Task SaveTenantIntegrationAsync(TenantIntegration integration, CancellationToken ct);
    Task<IReadOnlyList<Olt>> ListOltsAsync(CancellationToken ct);
    Task<Olt?> GetOltByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<NapBox>> ListNapBoxesAsync(CancellationToken ct);
    Task<NapBox?> GetNapBoxByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<DistributionCabinet>> ListCabinetsAsync(CancellationToken ct);
    Task<DistributionCabinet?> GetCabinetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<FiberRoute>> ListFiberRoutesAsync(CancellationToken ct);
    Task<FiberRoute?> GetFiberRouteByIdAsync(Guid routeId, CancellationToken ct);
    Task<IReadOnlyList<FiberStrand>> ListFiberStrandsAsync(Guid fiberRouteId, CancellationToken ct);
    Task AddFiberStrandsAsync(IReadOnlyList<FiberStrand> strands, CancellationToken ct);
    Task UpdateFiberStrandsAsync(IReadOnlyList<FiberStrand> strands, CancellationToken ct);
    Task<IReadOnlyList<NapInternalSplitter>> ListNapSplittersAsync(Guid napBoxId, CancellationToken ct);
    Task ReplaceNapSplittersAsync(Guid napBoxId, IReadOnlyList<NapInternalSplitter> splitters, CancellationToken ct);
    Task<IReadOnlyList<FieldPhoto>> ListNapPhotosAsync(Guid napBoxId, CancellationToken ct);
    Task<int> CountNapPhotosAsync(Guid napBoxId, CancellationToken ct);
    Task<FieldPhoto?> GetFieldPhotoByIdAsync(Guid photoId, CancellationToken ct);
    Task AddFieldPhotoAsync(FieldPhoto photo, CancellationToken ct);
    Task DeleteFieldPhotoAsync(FieldPhoto photo, CancellationToken ct);
    Task<IReadOnlyList<CableReserve>> ListCableReservesAsync(CancellationToken ct);
    Task<IReadOnlyList<Onu>> ListOnusAsync(CancellationToken ct);
    Task<Onu?> GetOnuByIdAsync(Guid onuId, CancellationToken ct);
    Task<Onu?> GetOnuByExternalIdAsync(string externalId, CancellationToken ct);
    Task<IReadOnlyList<MassOutageAlert>> ListActiveAlertsAsync(CancellationToken ct);
    Task<IReadOnlyList<MassOutageAlert>> ListAlertsAsync(bool includeResolved, CancellationToken ct);
    Task AddCoverageQueryLogAsync(CoverageQueryLog log, CancellationToken ct);
    Task<IReadOnlyList<CoverageQueryLog>> ListUncoveredQueriesAsync(int limit, CancellationToken ct);
    Task<Dictionary<Guid, OnuSignalHistory>> GetLatestOnuSignalHistoriesAsync(
        IReadOnlyList<Guid> onuIds,
        CancellationToken ct);
    Task RecordOnuSignalHistoriesAsync(IReadOnlyList<OnuSignalHistory> samples, CancellationToken ct);
    Task<IReadOnlyList<OnuSignalHistory>> ListOnuSignalHistoryAsync(
        Guid onuId,
        int days,
        CancellationToken ct);
    Task SaveSyncSnapshotAsync(
        IReadOnlyList<Olt> olts,
        IReadOnlyList<NapBox> napBoxes,
        IReadOnlyList<DistributionCabinet> cabinets,
        IReadOnlyList<Onu> onus,
        CancellationToken ct);
    Task AddNapBoxAsync(NapBox napBox, CancellationToken ct);
    Task UpdateNapBoxAsync(NapBox napBox, CancellationToken ct);
    Task DeleteNapBoxAsync(NapBox napBox, CancellationToken ct);
    Task UpdateOnuAsync(Onu onu, CancellationToken ct);
    Task UpdateOnusAsync(IReadOnlyList<Onu> onus, CancellationToken ct);
    Task AddFiberRouteAsync(FiberRoute route, CancellationToken ct);
    Task UpdateFiberRouteAsync(FiberRoute route, CancellationToken ct);
    Task AddCableReserveAsync(CableReserve reserve, CancellationToken ct);
    Task<AlertSyncChanges> SyncAlertsAsync(
        string scope,
        IReadOnlyList<MassOutageAlert> detectedAlerts,
        CancellationToken ct);
    Task<AlertSyncChanges> UpsertSingleAlertAsync(MassOutageAlert alert, CancellationToken ct);
    Task<MassOutageAlert?> ResolveAlertAsync(string scope, string referenceId, CancellationToken ct);
    Task MarkAlertTelegramNotifiedAsync(Guid alertId, CancellationToken ct);
}

public sealed record AlertSyncChanges(
    IReadOnlyList<MassOutageAlert> PendingNotificationAlerts,
    IReadOnlyList<MassOutageAlert> NewlyResolvedAlerts);

public sealed record QuotaLockResult(
    bool Acquired,
    int RetryAfterSeconds,
    string? Reason,
    IAsyncDisposable? Lease);

public interface ISmartOltQuotaGuard
{
    Task<QuotaLockResult> TryAcquireTenantSyncAsync(
        Guid tenantId,
        bool enforceCooldown,
        CancellationToken ct);
    void MarkTenantSyncCompleted(Guid tenantId);
    bool TryGetCachedOnuSignal(
        Guid tenantId,
        string onuExternalId,
        out SmartOltLiveSignalDto? cached);
    void CacheOnuSignal(Guid tenantId, string onuExternalId, SmartOltLiveSignalDto reading);
}

public sealed record SmartOltOltDto(
    string Id,
    string Name,
    string HardwareVersion,
    string IpAddress,
    bool SubscriptionExpired);

public sealed record SmartOltOdbDto(
    string Id,
    string Name,
    double? Latitude,
    double? Longitude,
    string? ExternalId,
    string ZoneId,
    string ZoneName);

public sealed record SmartOltCabinetDto(
    string Id,
    string Name,
    string? Address,
    string? Note,
    double? Latitude,
    double? Longitude);

public sealed record SmartOltOnuDto(
    string UniqueExternalId,
    string SerialNumber,
    string CustomerName,
    string? Address,
    string OltId,
    string OltName,
    string Board,
    string Port,
    string OnuIndex,
    string? OdbId,
    string? OdbName,
    int? OdbPort,
    string? SealNumber,
    OnuStatus Status,
    double? Signal1310Dbm,
    double? Signal1490Dbm,
    double? Latitude,
    double? Longitude,
    DateTime LastStatusChangeUtc);

public sealed record SmartOltLiveSignalDto(
    string UniqueExternalId,
    OnuStatus Status,
    double? Signal1310Dbm,
    double? Signal1490Dbm,
    DateTime CheckedUtc);

public sealed record SmartOltEventStreamUrlDto(
    string Url,
    int ExpiresInSeconds);

public sealed record SmartOltConnectionTestDto(
    bool Success,
    int TotalOlts,
    int ExpiredSubscriptionOlts,
    long LatencyMs,
    string Message);

public sealed record SmartOltOutagePonDto(
    string OltId,
    string OltName,
    string Board,
    string Port,
    int TotalOnus,
    int AffectedOnus,
    OutageCause Cause,
    string? PonDescription,
    string? OdbNames);

public interface ISmartOltGateway
{
    Task<IReadOnlyList<SmartOltOltDto>> GetOltsAsync(CancellationToken ct);
    Task<IReadOnlyList<SmartOltOdbDto>> GetSplittersAsync(CancellationToken ct);
    Task<IReadOnlyList<SmartOltCabinetDto>> GetCabinetsAsync(CancellationToken ct);
    Task<IReadOnlyList<SmartOltOnuDto>> GetPaginatedOnusAsync(CancellationToken ct);
    Task<SmartOltLiveSignalDto> QueryLiveOnuSignalAsync(string onuExternalId, CancellationToken ct);
    Task<IReadOnlyList<SmartOltOutagePonDto>> GetOutagePonsAsync(string? oltId, CancellationToken ct);
    Task<SmartOltEventStreamUrlDto?> GetEventStreamUrlAsync(CancellationToken ct);
    Task<SmartOltConnectionTestDto> TestConnectionAsync(string baseUrl, string apiKey, CancellationToken ct);
}

public interface IEncryptionService
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
}

public interface IPasswordHasherService
{
    string HashPassword(string plainPassword);
    bool VerifyPassword(string plainPassword, string passwordHash);
}

public sealed record IssuedJwtToken(string AccessToken, DateTime ExpiresUtc);

public interface IJwtTokenGenerator
{
    IssuedJwtToken GenerateToken(User user, string tenantName);
}

public interface ITelegramNotifier
{
    Task<bool> SendOutageAlertAsync(MassOutageAlert alert, CancellationToken ct);
    Task<bool> SendOutageRecoveryAsync(MassOutageAlert alert, CancellationToken ct);
}

public interface IWebhookOutageNotifier
{
    Task SendOutageEventAsync(string eventType, MassOutageAlert alert, CancellationToken ct);
}

public sealed record StoredPhotoFile(
    string FileName,
    string RelativePath,
    long SizeBytes);

public interface IFieldPhotoStorage
{
    Task<StoredPhotoFile> SaveAsync(
        Guid tenantId,
        Guid napBoxId,
        Stream content,
        string extension,
        CancellationToken ct);
    Task<StoredPhotoFile> SaveTicketPhotoAsync(
        Guid tenantId,
        Guid ticketId,
        Stream content,
        string extension,
        CancellationToken ct);
    Stream? OpenRead(string relativePath);
    void DeleteIfExists(string relativePath);
}
