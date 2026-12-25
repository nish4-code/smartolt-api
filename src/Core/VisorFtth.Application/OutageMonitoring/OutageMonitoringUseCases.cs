using VisorFtth.Application.Common;
using VisorFtth.Application.OutsidePlant;
using VisorFtth.Domain.Monitoring;
using VisorFtth.Domain.OpticalNetwork;

namespace VisorFtth.Application.OutageMonitoring;

public sealed record SimulateNapOutageRequest(Guid NapId, OutageCause Cause);

public sealed class OutageMonitoringUseCases(
    IFtthRepository repository,
    ITenantContext tenantContext,
    ITelegramNotifier telegramNotifier,
    IWebhookOutageNotifier webhookNotifier,
    ISmartOltGateway smartOltGateway)
{
    private const string NapScope = "NAP";
    private const string PonScope = "PON";
    private const string OltScope = "OLT";

    public Task<IReadOnlyList<MassOutageAlert>> GetActiveAlertsAsync(CancellationToken ct)
    {
        return repository.ListActiveAlertsAsync(ct);
    }

    public Task<IReadOnlyList<MassOutageAlert>> GetAlertsAsync(bool includeResolved, CancellationToken ct)
    {
        return repository.ListAlertsAsync(includeResolved, ct);
    }

    public async Task<IReadOnlyList<MassOutageAlert>> DetectMassOutagesAsync(CancellationToken ct)
    {
        var naps = await repository.ListNapBoxesAsync(ct);
        var onus = await repository.ListOnusAsync(ct);
        var now = DateTime.UtcNow;

        var napDetected = DetectNapOutages(naps, onus, now);
        var napChanges = await repository.SyncAlertsAsync(NapScope, napDetected, ct);
        await DispatchNotificationsAsync(napChanges, ct);

        var ponDetected = await DetectPonOutagesAsync(onus, now, ct);
        var ponChanges = await repository.SyncAlertsAsync(PonScope, ponDetected, ct);
        await DispatchNotificationsAsync(ponChanges, ct);

        return await repository.ListActiveAlertsAsync(ct);
    }

    public async Task HandlePonOutageStartedAsync(
        string oltId,
        string board,
        string port,
        OutageCause cause,
        CancellationToken ct)
    {
        var onus = await repository.ListOnusAsync(ct);
        var ponOnus = onus
            .Where(o =>
                string.Equals(o.SmartOltOltId, oltId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(o.Board, board, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(o.Port, port, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var outageStatus = MapCauseToStatus(cause);
        var now = DateTime.UtcNow;

        foreach (var onu in ponOnus)
        {
            onu.Status = outageStatus;
            onu.Signal1310Dbm = null;
            onu.Signal1490Dbm = null;
            onu.SignalQuality = SignalQuality.Unknown;
            onu.LastStatusChangeUtc = now;
        }

        if (ponOnus.Count > 0)
        {
            await repository.UpdateOnusAsync(ponOnus, ct);
        }

        var oltName = ponOnus.FirstOrDefault()?.OltName;
        var referenceId = $"{oltId}:{board}/{port}";
        var referenceName = string.IsNullOrWhiteSpace(oltName)
            ? $"OLT {oltId} PON {board}/{port}"
            : $"{oltName} PON {board}/{port}";

        var firstLocated = ponOnus.FirstOrDefault(o => o.Latitude.HasValue && o.Longitude.HasValue);

        var alert = new MassOutageAlert
        {
            TenantId = tenantContext.CurrentTenantId,
            Scope = PonScope,
            ReferenceId = referenceId,
            ReferenceName = referenceName,
            Cause = cause == OutageCause.None ? OutageCause.FiberCutLos : cause,
            AffectedOnus = ponOnus.Count,
            TotalOnus = ponOnus.Count,
            Latitude = firstLocated?.Latitude,
            Longitude = firstLocated?.Longitude,
            IsActive = true,
            DetectedUtc = now
        };

        var changes = await repository.UpsertSingleAlertAsync(alert, ct);
        await DispatchNotificationsAsync(changes, ct);
        await DetectMassOutagesAsync(ct);
    }

    public async Task HandlePonOutageEndedAsync(
        string oltId,
        string board,
        string port,
        CancellationToken ct)
    {
        var onus = await repository.ListOnusAsync(ct);
        var now = DateTime.UtcNow;
        var restoredOnus = onus
            .Where(o =>
                string.Equals(o.SmartOltOltId, oltId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(o.Board, board, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(o.Port, port, StringComparison.OrdinalIgnoreCase) &&
                o.Status != OnuStatus.Online)
            .ToList();

        foreach (var onu in restoredOnus)
        {
            onu.Status = OnuStatus.Online;
            onu.LastStatusChangeUtc = now;
        }

        if (restoredOnus.Count > 0)
        {
            await repository.UpdateOnusAsync(restoredOnus, ct);
        }

        var referenceId = $"{oltId}:{board}/{port}";
        var resolved = await repository.ResolveAlertAsync(PonScope, referenceId, ct);
        if (resolved is not null)
        {
            await telegramNotifier.SendOutageRecoveryAsync(resolved, ct);
            await webhookNotifier.SendOutageEventAsync("outage.resolved", resolved, ct);
        }

        await DetectMassOutagesAsync(ct);
    }

    public async Task HandleOltOutageStartedAsync(
        string oltId,
        string? oltName,
        OutageCause cause,
        CancellationToken ct)
    {
        var onus = await repository.ListOnusAsync(ct);
        var oltOnus = onus
            .Where(o => string.Equals(o.SmartOltOltId, oltId, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var outageStatus = MapCauseToStatus(cause);
        var now = DateTime.UtcNow;

        foreach (var onu in oltOnus)
        {
            onu.Status = outageStatus;
            onu.Signal1310Dbm = null;
            onu.Signal1490Dbm = null;
            onu.SignalQuality = SignalQuality.Unknown;
            onu.LastStatusChangeUtc = now;
        }

        if (oltOnus.Count > 0)
        {
            await repository.UpdateOnusAsync(oltOnus, ct);
        }

        var resolvedName = !string.IsNullOrWhiteSpace(oltName)
            ? oltName
            : oltOnus.FirstOrDefault()?.OltName ?? $"OLT {oltId}";

        var firstLocated = oltOnus.FirstOrDefault(o => o.Latitude.HasValue && o.Longitude.HasValue);

        var alert = new MassOutageAlert
        {
            TenantId = tenantContext.CurrentTenantId,
            Scope = OltScope,
            ReferenceId = oltId,
            ReferenceName = resolvedName,
            Cause = cause == OutageCause.None ? OutageCause.UnknownOffline : cause,
            AffectedOnus = oltOnus.Count,
            TotalOnus = oltOnus.Count,
            Latitude = firstLocated?.Latitude,
            Longitude = firstLocated?.Longitude,
            IsActive = true,
            DetectedUtc = now
        };

        var changes = await repository.UpsertSingleAlertAsync(alert, ct);
        await DispatchNotificationsAsync(changes, ct);
        await DetectMassOutagesAsync(ct);
    }

    public async Task HandleOltOutageEndedAsync(string oltId, CancellationToken ct)
    {
        var onus = await repository.ListOnusAsync(ct);
        var now = DateTime.UtcNow;
        var restoredOnus = onus
            .Where(o =>
                string.Equals(o.SmartOltOltId, oltId, StringComparison.OrdinalIgnoreCase) &&
                o.Status != OnuStatus.Online)
            .ToList();

        foreach (var onu in restoredOnus)
        {
            onu.Status = OnuStatus.Online;
            onu.LastStatusChangeUtc = now;
        }

        if (restoredOnus.Count > 0)
        {
            await repository.UpdateOnusAsync(restoredOnus, ct);
        }

        var resolved = await repository.ResolveAlertAsync(OltScope, oltId, ct);
        if (resolved is not null)
        {
            await telegramNotifier.SendOutageRecoveryAsync(resolved, ct);
            await webhookNotifier.SendOutageEventAsync("outage.resolved", resolved, ct);
        }

        await DetectMassOutagesAsync(ct);
    }

    public async Task<IReadOnlyList<MassOutageAlert>> SimulateNapOutageAsync(
        SimulateNapOutageRequest request,
        CancellationToken ct)
    {
        var nap = await repository.GetNapBoxByIdAsync(request.NapId, ct);
        if (nap is null)
        {
            return await repository.ListActiveAlertsAsync(ct);
        }

        var onus = await repository.ListOnusAsync(ct);
        var napOnus = OutsidePlantUseCases.FilterOnusForNap(onus, nap);
        var newStatus = MapCauseToStatus(request.Cause);

        foreach (var onu in napOnus)
        {
            onu.Status = newStatus;
            onu.Signal1310Dbm = newStatus == OnuStatus.Online ? -19.4 : null;
            onu.Signal1490Dbm = newStatus == OnuStatus.Online ? -19.9 : null;
            onu.SignalQuality = Onu.ClassifySignal(onu.Signal1310Dbm, onu.Signal1490Dbm);
            onu.LastStatusChangeUtc = DateTime.UtcNow;
        }

        if (napOnus.Count > 0)
        {
            await repository.UpdateOnusAsync(napOnus, ct);
        }

        return await DetectMassOutagesAsync(ct);
    }

    private List<MassOutageAlert> DetectNapOutages(
        IReadOnlyList<Domain.OutsidePlant.NapBox> naps,
        IReadOnlyList<Onu> onus,
        DateTime now)
    {
        var detected = new List<MassOutageAlert>();

        foreach (var nap in naps)
        {
            var napOnus = OutsidePlantUseCases.FilterOnusForNap(onus, nap);
            if (napOnus.Count < 2)
            {
                continue;
            }

            var losCount = napOnus.Count(o => o.Status == OnuStatus.Los);
            var powerCount = napOnus.Count(o => o.Status == OnuStatus.PowerFail);
            var offlineCount = napOnus.Count(o => o.Status == OnuStatus.Offline);
            var totalDown = losCount + powerCount + offlineCount;

            if (totalDown < Math.Max(2, (int)Math.Ceiling(napOnus.Count * 0.5)))
            {
                continue;
            }

            var cause = ResolveDominantCause(losCount, powerCount, offlineCount);

            detected.Add(new MassOutageAlert
            {
                TenantId = tenantContext.CurrentTenantId,
                Scope = NapScope,
                ReferenceId = nap.Id.ToString(),
                ReferenceName = nap.Name,
                Cause = cause,
                AffectedOnus = totalDown,
                TotalOnus = napOnus.Count,
                Latitude = nap.Latitude,
                Longitude = nap.Longitude,
                IsActive = true,
                DetectedUtc = now
            });
        }

        return detected;
    }

    private async Task<List<MassOutageAlert>> DetectPonOutagesAsync(
        IReadOnlyList<Onu> onus,
        DateTime now,
        CancellationToken ct)
    {
        var detectedByRef = new Dictionary<string, MassOutageAlert>(StringComparer.OrdinalIgnoreCase);

        var ponGroups = onus
            .Where(o =>
                !string.IsNullOrWhiteSpace(o.SmartOltOltId) &&
                !string.IsNullOrWhiteSpace(o.Board) &&
                !string.IsNullOrWhiteSpace(o.Port))
            .GroupBy(o => $"{o.SmartOltOltId}:{o.Board}/{o.Port}", StringComparer.OrdinalIgnoreCase);

        foreach (var group in ponGroups)
        {
            var ponOnus = group.ToList();
            if (ponOnus.Count < 2)
            {
                continue;
            }

            var losCount = ponOnus.Count(o => o.Status == OnuStatus.Los);
            var powerCount = ponOnus.Count(o => o.Status == OnuStatus.PowerFail);
            var offlineCount = ponOnus.Count(o => o.Status == OnuStatus.Offline);
            var totalDown = losCount + powerCount + offlineCount;

            if (totalDown < Math.Max(2, (int)Math.Ceiling(ponOnus.Count * 0.5)))
            {
                continue;
            }

            var sample = ponOnus[0];
            var located = ponOnus.FirstOrDefault(o => o.Latitude.HasValue && o.Longitude.HasValue);
            var referenceName = string.IsNullOrWhiteSpace(sample.OltName)
                ? $"OLT {sample.SmartOltOltId} PON {sample.Board}/{sample.Port}"
                : $"{sample.OltName} PON {sample.Board}/{sample.Port}";

            detectedByRef[group.Key] = new MassOutageAlert
            {
                TenantId = tenantContext.CurrentTenantId,
                Scope = PonScope,
                ReferenceId = group.Key,
                ReferenceName = referenceName,
                Cause = ResolveDominantCause(losCount, powerCount, offlineCount),
                AffectedOnus = totalDown,
                TotalOnus = ponOnus.Count,
                Latitude = located?.Latitude,
                Longitude = located?.Longitude,
                IsActive = true,
                DetectedUtc = now
            };
        }

        try
        {
            var remoteOutagePons = await smartOltGateway.GetOutagePonsAsync(null, ct);
            foreach (var remote in remoteOutagePons)
            {
                var refId = $"{remote.OltId}:{remote.Board}/{remote.Port}";
                if (detectedByRef.ContainsKey(refId))
                {
                    continue;
                }

                var matchingOnu = onus.FirstOrDefault(o =>
                    string.Equals(o.SmartOltOltId, remote.OltId, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(o.Board, remote.Board, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(o.Port, remote.Port, StringComparison.OrdinalIgnoreCase) &&
                    o.Latitude.HasValue &&
                    o.Longitude.HasValue);

                var label = string.IsNullOrWhiteSpace(remote.OltName)
                    ? $"OLT {remote.OltId} PON {remote.Board}/{remote.Port}"
                    : $"{remote.OltName} PON {remote.Board}/{remote.Port}";

                detectedByRef[refId] = new MassOutageAlert
                {
                    TenantId = tenantContext.CurrentTenantId,
                    Scope = PonScope,
                    ReferenceId = refId,
                    ReferenceName = label,
                    Cause = remote.Cause == OutageCause.None ? OutageCause.FiberCutLos : remote.Cause,
                    AffectedOnus = Math.Max(1, remote.AffectedOnus),
                    TotalOnus = Math.Max(remote.TotalOnus, remote.AffectedOnus),
                    Latitude = matchingOnu?.Latitude,
                    Longitude = matchingOnu?.Longitude,
                    IsActive = true,
                    DetectedUtc = now
                };
            }
        }
        catch
        {
        }

        return detectedByRef.Values.ToList();
    }

    private async Task DispatchNotificationsAsync(AlertSyncChanges changes, CancellationToken ct)
    {
        foreach (var alert in changes.PendingNotificationAlerts)
        {
            if (alert.TelegramNotified)
            {
                continue;
            }

            var sent = await telegramNotifier.SendOutageAlertAsync(alert, ct);
            await webhookNotifier.SendOutageEventAsync("outage.started", alert, ct);

            if (sent)
            {
                await repository.MarkAlertTelegramNotifiedAsync(alert.Id, ct);
            }
        }

        foreach (var resolved in changes.NewlyResolvedAlerts)
        {
            await telegramNotifier.SendOutageRecoveryAsync(resolved, ct);
            await webhookNotifier.SendOutageEventAsync("outage.resolved", resolved, ct);
        }
    }

    private static OutageCause ResolveDominantCause(int losCount, int powerCount, int offlineCount)
    {
        if (losCount >= powerCount && losCount >= offlineCount)
        {
            return OutageCause.FiberCutLos;
        }

        return powerCount >= offlineCount ? OutageCause.PowerOutage : OutageCause.UnknownOffline;
    }

    private static OnuStatus MapCauseToStatus(OutageCause cause) => cause switch
    {
        OutageCause.FiberCutLos => OnuStatus.Los,
        OutageCause.PowerOutage => OnuStatus.PowerFail,
        OutageCause.UnknownOffline => OnuStatus.Offline,
        _ => OnuStatus.Online
    };
}
