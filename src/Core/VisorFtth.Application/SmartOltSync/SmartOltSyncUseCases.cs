using VisorFtth.Application.Common;
using VisorFtth.Application.OutageMonitoring;
using VisorFtth.Domain.OpticalNetwork;
using VisorFtth.Domain.OutsidePlant;

namespace VisorFtth.Application.SmartOltSync;

public sealed record SyncResultDto(
    int SyncedOlts,
    int ExpiredSubscriptionOlts,
    int SyncedNaps,
    int SyncedCabinets,
    int SyncedOnus,
    int DetectedAlerts,
    DateTime ExecutedUtc);

public sealed record SyncExecutionOutcome(
    bool Executed,
    SyncResultDto? Result,
    int RetryAfterSeconds,
    string? Message);

public sealed record LiveOnuSignalDto(
    string UniqueExternalId,
    string Status,
    string SignalQuality,
    double? Signal1310Dbm,
    double? Signal1490Dbm,
    DateTime CheckedUtc);

public sealed record OnuSignalPointDto(
    double? Signal1310Dbm,
    double? Signal1490Dbm,
    DateTime RecordedUtc);

public sealed record OnuSignalHistoryDto(
    Guid OnuId,
    string UniqueExternalId,
    string CustomerName,
    string SerialNumber,
    IReadOnlyList<OnuSignalPointDto> Points);

public sealed class SmartOltSyncUseCases(
    IFtthRepository repository,
    ISmartOltGateway smartOltGateway,
    ITenantContext tenantContext,
    OutageMonitoringUseCases outageMonitoring,
    ISmartOltQuotaGuard quotaGuard)
{
    private const double SignalChangeThresholdDbm = 0.05;
    private static readonly TimeSpan MinSampleInterval = TimeSpan.FromHours(1);

    public async Task<SyncResultDto> SyncTenantInfrastructureAsync(CancellationToken ct)
    {
        var tenantId = tenantContext.CurrentTenantId;
        var lockResult = await quotaGuard.TryAcquireTenantSyncAsync(tenantId, false, ct);
        await using var lease = lockResult.Lease;
        return await ExecuteSyncCoreAsync(tenantId, ct);
    }

    public async Task<SyncExecutionOutcome> TryManualSyncTenantInfrastructureAsync(CancellationToken ct)
    {
        var tenantId = tenantContext.CurrentTenantId;
        var lockResult = await quotaGuard.TryAcquireTenantSyncAsync(tenantId, true, ct);
        if (!lockResult.Acquired)
        {
            return new SyncExecutionOutcome(
                false,
                null,
                lockResult.RetryAfterSeconds,
                lockResult.Reason);
        }

        await using var lease = lockResult.Lease;
        var result = await ExecuteSyncCoreAsync(tenantId, ct);
        return new SyncExecutionOutcome(true, result, 0, null);
    }

    public async Task<LiveOnuSignalDto?> RefreshSingleOnuSignalAsync(string onuExternalId, CancellationToken ct)
    {
        var tenantId = tenantContext.CurrentTenantId;
        if (quotaGuard.TryGetCachedOnuSignal(tenantId, onuExternalId, out var cached) && cached is not null)
        {
            return new LiveOnuSignalDto(
                cached.UniqueExternalId,
                cached.Status.ToString(),
                Onu.ClassifySignal(cached.Signal1310Dbm, cached.Signal1490Dbm).ToString(),
                cached.Signal1310Dbm,
                cached.Signal1490Dbm,
                cached.CheckedUtc);
        }

        var onu = await repository.GetOnuByExternalIdAsync(onuExternalId, ct);
        if (onu is null)
        {
            return null;
        }

        var reading = await smartOltGateway.QueryLiveOnuSignalAsync(onuExternalId, ct);
        onu.Status = reading.Status;
        onu.Signal1310Dbm = reading.Signal1310Dbm;
        onu.Signal1490Dbm = reading.Signal1490Dbm;
        onu.SignalQuality = Onu.ClassifySignal(reading.Signal1310Dbm, reading.Signal1490Dbm);
        onu.LastStatusChangeUtc = reading.CheckedUtc;

        await repository.UpdateOnuAsync(onu, ct);
        await RecordSignalSamplesIfChangedAsync(tenantId, [onu], reading.CheckedUtc, ct);
        quotaGuard.CacheOnuSignal(tenantId, onuExternalId, reading);

        return new LiveOnuSignalDto(
            onu.UniqueExternalId,
            onu.Status.ToString(),
            onu.SignalQuality.ToString(),
            onu.Signal1310Dbm,
            onu.Signal1490Dbm,
            reading.CheckedUtc);
    }

    public async Task<OnuSignalHistoryDto?> GetOnuSignalHistoryAsync(
        Guid onuId,
        int days,
        CancellationToken ct)
    {
        var onu = await repository.GetOnuByIdAsync(onuId, ct);
        if (onu is null)
        {
            return null;
        }

        var safeDays = Math.Clamp(days, 1, 90);
        var history = await repository.ListOnuSignalHistoryAsync(onuId, safeDays, ct);
        var points = history
            .Select(h => new OnuSignalPointDto(h.Signal1310Dbm, h.Signal1490Dbm, h.RecordedUtc))
            .ToList();

        return new OnuSignalHistoryDto(
            onu.Id,
            onu.UniqueExternalId,
            onu.CustomerName,
            onu.SerialNumber,
            points);
    }

    private async Task<SyncResultDto> ExecuteSyncCoreAsync(Guid tenantId, CancellationToken ct)
    {
        var tenant = await repository.GetTenantAsync(tenantId, ct);
        var defaultCapacity = tenant?.DefaultNapPortCapacity ?? 8;

        var oltsDto = await smartOltGateway.GetOltsAsync(ct);
        var odbsDto = await smartOltGateway.GetSplittersAsync(ct);
        var cabinetsDto = await smartOltGateway.GetCabinetsAsync(ct);
        var onusDto = await smartOltGateway.GetPaginatedOnusAsync(ct);

        var existingNaps = (await repository.ListNapBoxesAsync(ct))
            .ToDictionary(n => n.SmartOltOdbId, StringComparer.OrdinalIgnoreCase);

        var executedUtc = DateTime.UtcNow;

        var olts = oltsDto.Select(o => new Olt
        {
            TenantId = tenantId,
            SmartOltId = o.Id,
            Name = o.Name,
            HardwareVersion = o.HardwareVersion,
            IpAddress = o.IpAddress,
            SubscriptionExpired = o.SubscriptionExpired
        }).ToList();

        var naps = odbsDto.Select(odb =>
        {
            existingNaps.TryGetValue(odb.Id, out var existing);
            return new NapBox
            {
                Id = existing?.Id ?? Guid.NewGuid(),
                TenantId = tenantId,
                SmartOltOdbId = odb.Id,
                ExternalId = odb.ExternalId,
                Name = odb.Name,
                ZoneId = odb.ZoneId,
                ZoneName = odb.ZoneName,
                Latitude = odb.Latitude ?? existing?.Latitude,
                Longitude = odb.Longitude ?? existing?.Longitude,
                PortCapacity = existing?.PortCapacity ?? defaultCapacity,
                FieldNote = existing?.FieldNote,
                UpdatedUtc = executedUtc
            };
        }).ToList();

        var cabinets = cabinetsDto.Select(c => new DistributionCabinet
        {
            TenantId = tenantId,
            SmartOltCabinetId = c.Id,
            Name = c.Name,
            Address = c.Address,
            Note = c.Note,
            Latitude = c.Latitude,
            Longitude = c.Longitude
        }).ToList();

        var onus = onusDto.Select(o => new Onu
        {
            TenantId = tenantId,
            UniqueExternalId = o.UniqueExternalId,
            SerialNumber = o.SerialNumber,
            CustomerName = o.CustomerName,
            Address = o.Address,
            SmartOltOltId = o.OltId,
            OltName = o.OltName,
            Board = o.Board,
            Port = o.Port,
            OnuIndex = o.OnuIndex,
            SmartOltOdbId = o.OdbId,
            OdbName = o.OdbName,
            OdbPort = o.OdbPort,
            SealNumber = o.SealNumber,
            Status = o.Status,
            SignalQuality = Onu.ClassifySignal(o.Signal1310Dbm, o.Signal1490Dbm),
            Signal1310Dbm = o.Signal1310Dbm,
            Signal1490Dbm = o.Signal1490Dbm,
            Latitude = o.Latitude,
            Longitude = o.Longitude,
            LastStatusChangeUtc = o.LastStatusChangeUtc
        }).ToList();

        await repository.SaveSyncSnapshotAsync(olts, naps, cabinets, onus, ct);

        var persistedOnus = await repository.ListOnusAsync(ct);
        await RecordSignalSamplesIfChangedAsync(tenantId, persistedOnus, executedUtc, ct);

        var integration = await repository.GetTenantIntegrationAsync(tenantId, ct);
        if (integration is not null)
        {
            integration.LastSyncUtc = executedUtc;
            await repository.SaveTenantIntegrationAsync(integration, ct);
        }

        quotaGuard.MarkTenantSyncCompleted(tenantId);

        var alerts = await outageMonitoring.DetectMassOutagesAsync(ct);

        return new SyncResultDto(
            olts.Count,
            olts.Count(o => o.SubscriptionExpired),
            naps.Count,
            cabinets.Count,
            persistedOnus.Count,
            alerts.Count,
            executedUtc);
    }

    private async Task RecordSignalSamplesIfChangedAsync(
        Guid tenantId,
        IReadOnlyList<Onu> onus,
        DateTime recordedUtc,
        CancellationToken ct)
    {
        var measurable = onus
            .Where(o => o.Signal1310Dbm.HasValue || o.Signal1490Dbm.HasValue)
            .ToList();

        if (measurable.Count == 0)
        {
            return;
        }

        var latestByOnu = await repository.GetLatestOnuSignalHistoriesAsync(
            measurable.Select(o => o.Id).ToList(),
            ct);

        var samplesToInsert = new List<OnuSignalHistory>();

        foreach (var onu in measurable)
        {
            var shouldRecord = true;
            if (latestByOnu.TryGetValue(onu.Id, out var latest))
            {
                var elapsed = recordedUtc - latest.RecordedUtc;
                var changed1310 = HasMeaningfulDiff(onu.Signal1310Dbm, latest.Signal1310Dbm);
                var changed1490 = HasMeaningfulDiff(onu.Signal1490Dbm, latest.Signal1490Dbm);
                shouldRecord = changed1310 || changed1490 || elapsed >= MinSampleInterval;
            }

            if (shouldRecord)
            {
                samplesToInsert.Add(new OnuSignalHistory
                {
                    TenantId = tenantId,
                    OnuId = onu.Id,
                    Signal1310Dbm = onu.Signal1310Dbm,
                    Signal1490Dbm = onu.Signal1490Dbm,
                    RecordedUtc = recordedUtc
                });
            }
        }

        if (samplesToInsert.Count > 0)
        {
            await repository.RecordOnuSignalHistoriesAsync(samplesToInsert, ct);
        }
    }

    private static bool HasMeaningfulDiff(double? current, double? previous)
    {
        if (current.HasValue != previous.HasValue)
        {
            return true;
        }

        if (!current.HasValue || !previous.HasValue)
        {
            return false;
        }

        return Math.Abs(current.Value - previous.Value) >= SignalChangeThresholdDbm;
    }
}
