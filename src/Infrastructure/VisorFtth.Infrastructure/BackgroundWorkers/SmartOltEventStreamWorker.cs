using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VisorFtth.Application.Common;
using VisorFtth.Application.OutageMonitoring;
using VisorFtth.Application.SmartOltSync;
using VisorFtth.Domain.OpticalNetwork;

namespace VisorFtth.Infrastructure.BackgroundWorkers;

public sealed class SmartOltEventStreamWorker(
    IServiceScopeFactory scopeFactory,
    IHttpClientFactory httpClientFactory,
    ILogger<SmartOltEventStreamWorker> logger) : BackgroundService
{
    private readonly ConcurrentDictionary<Guid, string> _lastEventIds = new();
    private readonly ConcurrentDictionary<Guid, ActiveTenantStream> _activeStreams = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ReconcileTenantStreamsAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Error reconciling SmartOLT SSE tenant streams.");
                }

                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
            }
        }
        finally
        {
            await StopAllStreamsAsync();
        }
    }

    private async Task ReconcileTenantStreamsAsync(CancellationToken stoppingToken)
    {
        using var scope = scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFtthRepository>();
        var tenants = await repository.ListActiveTenantsAsync(stoppingToken);
        var eligibleTenants = new HashSet<Guid>();

        foreach (var tenant in tenants)
        {
            var integration = await repository.GetTenantIntegrationAsync(tenant.Id, stoppingToken);
            if (integration is null ||
                integration.UseLocalMock ||
                string.IsNullOrWhiteSpace(integration.SmartOltBaseUrl) ||
                string.IsNullOrWhiteSpace(integration.EncryptedSmartOltApiKey))
            {
                continue;
            }

            eligibleTenants.Add(tenant.Id);

            if (_activeStreams.TryGetValue(tenant.Id, out var existing) && !existing.WorkerTask.IsCompleted)
            {
                continue;
            }

            if (existing is not null)
            {
                existing.Cts.Dispose();
                _activeStreams.TryRemove(tenant.Id, out _);
            }

            var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            var workerTask = RunTenantStreamLoopAsync(tenant.Id, linkedCts.Token);
            _activeStreams[tenant.Id] = new ActiveTenantStream(workerTask, linkedCts);
        }

        foreach (var active in _activeStreams.ToArray())
        {
            if (eligibleTenants.Contains(active.Key))
            {
                continue;
            }

            if (_activeStreams.TryRemove(active.Key, out var removed))
            {
                await removed.Cts.CancelAsync();
                removed.Cts.Dispose();
            }
        }
    }

    private async Task StopAllStreamsAsync()
    {
        var tasks = new List<Task>();
        foreach (var entry in _activeStreams.ToArray())
        {
            if (_activeStreams.TryRemove(entry.Key, out var removed))
            {
                await removed.Cts.CancelAsync();
                tasks.Add(removed.WorkerTask);
                removed.Cts.Dispose();
            }
        }

        if (tasks.Count > 0)
        {
            try
            {
                await Task.WhenAll(tasks);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    private async Task RunTenantStreamLoopAsync(Guid tenantId, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await ConsumeTenantStreamAsync(tenantId, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Error in SSE stream for tenant {TenantId}. Retrying in 15s.", tenantId);
                await Task.Delay(TimeSpan.FromSeconds(15), ct);
            }
        }
    }

    private async Task ConsumeTenantStreamAsync(Guid tenantId, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenantContext.SetTenant(tenantId);

        var gateway = scope.ServiceProvider.GetRequiredService<ISmartOltGateway>();
        var streamInfo = await gateway.GetEventStreamUrlAsync(ct);
        if (streamInfo is null)
        {
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            return;
        }

        var client = httpClientFactory.CreateClient("SmartOltSse");
        using var request = new HttpRequestMessage(HttpMethod.Get, streamInfo.Url);
        if (_lastEventIds.TryGetValue(tenantId, out var lastId) && !string.IsNullOrWhiteSpace(lastId))
        {
            request.Headers.TryAddWithoutValidation("Last-Event-ID", lastId);
        }

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
        {
            await Task.Delay(TimeSpan.FromSeconds(20), ct);
            return;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        string? currentEvent = null;

        while (!ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(ct);
            if (line is null)
            {
                break;
            }

            if (line.StartsWith(":", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("id:", StringComparison.OrdinalIgnoreCase))
            {
                _lastEventIds[tenantId] = line[3..].Trim();
                continue;
            }

            if (line.StartsWith("event:", StringComparison.OrdinalIgnoreCase))
            {
                currentEvent = line[6..].Trim();
                continue;
            }

            if (line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                var payload = line[5..].Trim();
                await ProcessSseEventAsync(tenantId, currentEvent ?? string.Empty, payload, ct);
                if (currentEvent is "expired" or "disabled")
                {
                    break;
                }
            }
        }
    }

    private async Task ProcessSseEventAsync(
        Guid tenantId,
        string eventType,
        string payloadJson,
        CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenantContext.SetTenant(tenantId);

        if (eventType == "resync")
        {
            var sync = scope.ServiceProvider.GetRequiredService<SmartOltSyncUseCases>();
            await sync.SyncTenantInfrastructureAsync(ct);
            return;
        }

        if (eventType is "pon.outage_started" or "pon.outage_ended" or "olt.outage_started" or "olt.outage_ended")
        {
            await ProcessOutageEventAsync(scope.ServiceProvider, eventType, payloadJson, ct);
            return;
        }

        if (eventType is not ("onu.status_changed" or "onu.signal_changed"))
        {
            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(payloadJson);
            var root = doc.RootElement;
            var externalId = ReadStringProperty(root, "onu_external_id")
                ?? ReadStringProperty(root, "unique_external_id");

            if (string.IsNullOrWhiteSpace(externalId))
            {
                return;
            }

            var repo = scope.ServiceProvider.GetRequiredService<IFtthRepository>();
            var onu = await repo.GetOnuByExternalIdAsync(externalId, ct);
            if (onu is null)
            {
                return;
            }

            var statusText = ReadStringProperty(root, "status");
            if (!string.IsNullOrWhiteSpace(statusText))
            {
                onu.Status = statusText.Trim().ToLowerInvariant() switch
                {
                    "online" => OnuStatus.Online,
                    "los" => OnuStatus.Los,
                    "power fail" or "powerfail" => OnuStatus.PowerFail,
                    _ => OnuStatus.Offline
                };
                onu.LastStatusChangeUtc = DateTime.UtcNow;
            }

            if (TryParseDbm(root, "signal_1310", out var dbm1310))
            {
                onu.Signal1310Dbm = dbm1310;
            }

            if (TryParseDbm(root, "signal_1490", out var dbm1490))
            {
                onu.Signal1490Dbm = dbm1490;
            }

            if (onu.Signal1310Dbm.HasValue || onu.Signal1490Dbm.HasValue)
            {
                onu.SignalQuality = Onu.ClassifySignal(onu.Signal1310Dbm, onu.Signal1490Dbm);
            }

            await repo.UpdateOnuAsync(onu, ct);

            if (eventType == "onu.status_changed")
            {
                var monitoring = scope.ServiceProvider.GetRequiredService<OutageMonitoringUseCases>();
                await monitoring.DetectMassOutagesAsync(ct);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to process SSE event {EventType}.", eventType);
        }
    }

    private async Task ProcessOutageEventAsync(
        IServiceProvider serviceProvider,
        string eventType,
        string payloadJson,
        CancellationToken ct)
    {
        try
        {
            using var doc = JsonDocument.Parse(payloadJson);
            var root = doc.RootElement;
            var monitoring = serviceProvider.GetRequiredService<OutageMonitoringUseCases>();
            var oltId = ReadStringProperty(root, "olt_id");

            if (string.IsNullOrWhiteSpace(oltId))
            {
                return;
            }

            if (eventType is "pon.outage_started" or "pon.outage_ended")
            {
                var (board, port) = ExtractBoardAndPort(root);
                if (string.IsNullOrWhiteSpace(board) || string.IsNullOrWhiteSpace(port))
                {
                    return;
                }

                if (eventType == "pon.outage_started")
                {
                    var cause = ParseOutageCause(root, OutageCause.FiberCutLos);
                    await monitoring.HandlePonOutageStartedAsync(oltId, board, port, cause, ct);
                }
                else
                {
                    await monitoring.HandlePonOutageEndedAsync(oltId, board, port, ct);
                }

                return;
            }

            if (eventType == "olt.outage_started")
            {
                var oltName = ReadStringProperty(root, "olt_name");
                var cause = ParseOutageCause(root, OutageCause.UnknownOffline);
                await monitoring.HandleOltOutageStartedAsync(oltId, oltName, cause, ct);
            }
            else if (eventType == "olt.outage_ended")
            {
                await monitoring.HandleOltOutageEndedAsync(oltId, ct);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to process SSE outage event {EventType}.", eventType);
        }
    }

    private static (string? Board, string? Port) ExtractBoardAndPort(JsonElement root)
    {
        var board = ReadStringProperty(root, "board");
        var port = ReadStringProperty(root, "port");

        if (!string.IsNullOrWhiteSpace(board) && !string.IsNullOrWhiteSpace(port))
        {
            return (board, port);
        }

        var combined = ReadStringProperty(root, "pon_port") ?? ReadStringProperty(root, "pon");
        if (!string.IsNullOrWhiteSpace(combined) && combined.Contains('/'))
        {
            var parts = combined.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length >= 2)
            {
                return (parts[^2], parts[^1]);
            }
        }

        return (board, port);
    }

    private static OutageCause ParseOutageCause(JsonElement root, OutageCause defaultCause)
    {
        var raw = ReadStringProperty(root, "cause")
            ?? ReadStringProperty(root, "outage_type")
            ?? ReadStringProperty(root, "status");

        if (string.IsNullOrWhiteSpace(raw))
        {
            return defaultCause;
        }

        return raw.Trim().ToLowerInvariant() switch
        {
            "los" or "fiber_cut" or "fibercut" => OutageCause.FiberCutLos,
            "power" or "power fail" or "powerfail" or "power_fail" => OutageCause.PowerOutage,
            "offline" => OutageCause.UnknownOffline,
            _ => defaultCause
        };
    }

    private static bool TryParseDbm(JsonElement root, string propertyName, out double dbm)
    {
        dbm = 0;
        var raw = ReadStringProperty(root, propertyName);
        if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "-")
        {
            return false;
        }

        var cleaned = raw.Replace("dBm", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        return double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out dbm);
    }

    private static string? ReadStringProperty(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var el) || el.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return el.ValueKind == JsonValueKind.String ? el.GetString() : el.ToString();
    }

    private sealed record ActiveTenantStream(Task WorkerTask, CancellationTokenSource Cts);
}
