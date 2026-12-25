using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using VisorFtth.Application.Common;
using VisorFtth.Domain.OpticalNetwork;

namespace VisorFtth.Infrastructure.SmartOlt;

public sealed class SmartOltHttpClient(
    IHttpClientFactory httpClientFactory,
    ILogger<SmartOltHttpClient> logger)
{
    private const int MaxRateLimitRetries = 3;

    public async Task<IReadOnlyList<SmartOltOltDto>> GetOltsAsync(
        string baseUrl,
        string apiKey,
        CancellationToken ct)
    {
        using var doc = await GetJsonAsync(baseUrl, apiKey, "/api/system/get_olts", ct);
        if (doc is null || !doc.RootElement.TryGetProperty("response", out var list) || list.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var result = new List<SmartOltOltDto>();
        foreach (var el in list.EnumerateArray())
        {
            result.Add(new SmartOltOltDto(
                ReadString(el, "id"),
                ReadString(el, "name"),
                ReadString(el, "olt_hardware_version"),
                ReadString(el, "ip"),
                el.TryGetProperty("subscription_expired", out var exp) && exp.ValueKind == JsonValueKind.True));
        }

        return result;
    }

    public async Task<IReadOnlyList<SmartOltOdbDto>> GetSplittersAsync(
        string baseUrl,
        string apiKey,
        CancellationToken ct)
    {
        using var zonesDoc = await GetJsonAsync(baseUrl, apiKey, "/api/system/get_zones", ct);
        var zoneIds = new List<string>();
        if (zonesDoc is not null &&
            zonesDoc.RootElement.TryGetProperty("response", out var zonesArr) &&
            zonesArr.ValueKind == JsonValueKind.Array)
        {
            foreach (var z in zonesArr.EnumerateArray())
            {
                var id = ReadString(z, "id");
                if (!string.IsNullOrWhiteSpace(id))
                {
                    zoneIds.Add(id);
                }
            }
        }

        if (zoneIds.Count == 0)
        {
            zoneIds.Add("0");
        }

        var result = new Dictionary<string, SmartOltOdbDto>(StringComparer.OrdinalIgnoreCase);
        foreach (var zoneId in zoneIds)
        {
            using var odbsDoc = await GetJsonAsync(baseUrl, apiKey, $"/api/system/get_odbs/{zoneId}", ct);
            if (odbsDoc is null ||
                !odbsDoc.RootElement.TryGetProperty("response", out var arr) ||
                arr.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var el in arr.EnumerateArray())
            {
                var id = ReadString(el, "id");
                if (string.IsNullOrWhiteSpace(id))
                {
                    continue;
                }

                result[id] = new SmartOltOdbDto(
                    id,
                    ReadString(el, "name"),
                    ReadDouble(el, "latitude"),
                    ReadDouble(el, "longitude"),
                    ReadNullableString(el, "external_id"),
                    ReadString(el, "zone_id"),
                    ReadString(el, "zone_name"));
            }
        }

        return result.Values.ToList();
    }

    public async Task<IReadOnlyList<SmartOltCabinetDto>> GetCabinetsAsync(
        string baseUrl,
        string apiKey,
        CancellationToken ct)
    {
        using var doc = await GetJsonAsync(baseUrl, apiKey, "/api/system/get_cabinets/0", ct);
        if (doc is null || !doc.RootElement.TryGetProperty("response", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var result = new List<SmartOltCabinetDto>();
        foreach (var el in arr.EnumerateArray())
        {
            result.Add(new SmartOltCabinetDto(
                ReadString(el, "id"),
                ReadString(el, "name"),
                ReadNullableString(el, "address"),
                ReadNullableString(el, "note"),
                ReadDouble(el, "latitude"),
                ReadDouble(el, "longitude")));
        }

        return result;
    }

    public async Task<IReadOnlyList<SmartOltOnuDto>> GetPaginatedOnusAsync(
        string baseUrl,
        string apiKey,
        CancellationToken ct)
    {
        var result = new List<SmartOltOnuDto>();
        var page = 1;
        const int pageSize = 100;

        while (!ct.IsCancellationRequested)
        {
            using var doc = await GetJsonAsync(
                baseUrl,
                apiKey,
                $"/api/onu/get_all_onus_details?page={page}&page_size={pageSize}",
                ct);

            if (doc is null ||
                !doc.RootElement.TryGetProperty("onus", out var arr) ||
                arr.ValueKind != JsonValueKind.Array)
            {
                break;
            }

            var pageCount = 0;
            foreach (var el in arr.EnumerateArray())
            {
                pageCount++;
                result.Add(new SmartOltOnuDto(
                    ReadString(el, "unique_external_id"),
                    ReadString(el, "sn"),
                    ReadString(el, "name"),
                    ReadNullableString(el, "address"),
                    ReadString(el, "olt_id"),
                    ReadString(el, "olt_name"),
                    ReadString(el, "board"),
                    ReadString(el, "port"),
                    ReadString(el, "onu"),
                    ReadNullableString(el, "odb_id"),
                    ReadNullableString(el, "odb_name"),
                    ReadInt(el, "odb_port"),
                    ReadNullableString(el, "seal_number"),
                    ParseStatus(ReadNullableString(el, "status")),
                    ParseDbm(ReadNullableString(el, "signal_1310")),
                    ParseDbm(ReadNullableString(el, "signal_1490")),
                    ReadDouble(el, "latitude"),
                    ReadDouble(el, "longitude"),
                    ParseUtcDate(ReadNullableString(el, "last_status_change"))));
            }

            if (pageCount < pageSize)
            {
                break;
            }

            page++;
            await Task.Delay(120, ct);
        }

        return result;
    }

    public async Task<SmartOltLiveSignalDto> QueryLiveOnuSignalAsync(
        string baseUrl,
        string apiKey,
        string onuExternalId,
        CancellationToken ct)
    {
        var encoded = Uri.EscapeDataString(onuExternalId);
        using var signalDoc = await GetJsonAsync(baseUrl, apiKey, $"/api/onu/get_onu_signal/{encoded}", ct);
        using var statusDoc = await GetJsonAsync(baseUrl, apiKey, $"/api/onu/get_onu_status/{encoded}", ct);

        var status = statusDoc is not null
            ? ParseStatus(ReadNullableString(statusDoc.RootElement, "onu_status"))
            : OnuStatus.Offline;

        var s1310 = signalDoc is not null
            ? ParseDbm(ReadNullableString(signalDoc.RootElement, "onu_signal_1310"))
            : null;
        var s1490 = signalDoc is not null
            ? ParseDbm(ReadNullableString(signalDoc.RootElement, "onu_signal_1490"))
            : null;

        return new SmartOltLiveSignalDto(onuExternalId, status, s1310, s1490, DateTime.UtcNow);
    }

    public async Task<IReadOnlyList<SmartOltOutagePonDto>> GetOutagePonsAsync(
        string baseUrl,
        string apiKey,
        string? oltId,
        CancellationToken ct)
    {
        var path = string.IsNullOrWhiteSpace(oltId)
            ? "/api/system/get_outage_pons"
            : $"/api/system/get_outage_pons/{Uri.EscapeDataString(oltId)}";

        using var doc = await GetJsonAsync(baseUrl, apiKey, path, ct);
        if (doc is null ||
            !doc.RootElement.TryGetProperty("response", out var resp) ||
            !resp.TryGetProperty("sections", out var sections) ||
            sections.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var result = new List<SmartOltOutagePonDto>();
        foreach (var section in sections.EnumerateArray())
        {
            var sectionKey = ReadString(section, "key").ToLowerInvariant();
            var cause = sectionKey switch
            {
                "los" => OutageCause.FiberCutLos,
                "power" => OutageCause.PowerOutage,
                _ => OutageCause.UnknownOffline
            };

            if (!section.TryGetProperty("groups", out var groups) || groups.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var group in groups.EnumerateArray())
            {
                if (!group.TryGetProperty("pons", out var pons) || pons.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var pon in pons.EnumerateArray())
                {
                    var parsedOltId = ReadString(pon, "olt_id");
                    var board = ReadString(pon, "board");
                    var port = ReadString(pon, "port");
                    if (string.IsNullOrWhiteSpace(parsedOltId) ||
                        string.IsNullOrWhiteSpace(board) ||
                        string.IsNullOrWhiteSpace(port))
                    {
                        continue;
                    }

                    var totalOnus = ReadInt(pon, "total_onus") ?? 0;
                    var losCount = ReadInt(pon, "los_count") ?? 0;
                    var powerCount = ReadInt(pon, "power_count") ?? 0;
                    var offlineCount = ReadInt(pon, "offline_count") ?? 0;
                    var affected = losCount + powerCount + offlineCount;

                    result.Add(new SmartOltOutagePonDto(
                        parsedOltId,
                        ReadString(pon, "olt_name"),
                        board,
                        port,
                        totalOnus,
                        affected > 0 ? affected : totalOnus,
                        cause,
                        ReadNullableString(pon, "pon_description"),
                        ReadNullableString(pon, "odb_names")));
                }
            }
        }

        return result;
    }

    public async Task<SmartOltEventStreamUrlDto?> GetEventStreamUrlAsync(
        string baseUrl,
        string apiKey,
        CancellationToken ct)
    {
        const string events =
            "onu.status_changed,onu.signal_changed,pon.outage_started,pon.outage_ended,olt.outage_started,olt.outage_ended";
        using var doc = await GetJsonAsync(
            baseUrl,
            apiKey,
            $"/api/onu/get_event_stream?events={Uri.EscapeDataString(events)}",
            ct);

        if (doc is null || !doc.RootElement.TryGetProperty("response", out var resp))
        {
            return null;
        }

        var url = ReadString(resp, "url");
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var expires = resp.TryGetProperty("expires_in", out var expEl) && expEl.TryGetInt32(out var secs)
            ? secs
            : 900;

        return new SmartOltEventStreamUrlDto(url, expires);
    }

    public async Task<SmartOltConnectionTestDto> TestConnectionAsync(
        string baseUrl,
        string apiKey,
        CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var olts = await GetOltsAsync(baseUrl, apiKey, ct);
            sw.Stop();
            var expired = olts.Count(o => o.SubscriptionExpired);
            return new SmartOltConnectionTestDto(
                true,
                olts.Count,
                expired,
                sw.ElapsedMilliseconds,
                $"Conexión exitosa: {olts.Count} OLTs visibles ({expired} con suscripción vencida).");
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new SmartOltConnectionTestDto(
                false,
                0,
                0,
                sw.ElapsedMilliseconds,
                $"No se pudo conectar con SmartOLT: {ex.Message}");
        }
    }

    private async Task<JsonDocument?> GetJsonAsync(
        string baseUrl,
        string apiKey,
        string relativePath,
        CancellationToken ct)
    {
        var client = httpClientFactory.CreateClient("SmartOltReadOnly");
        var url = $"{baseUrl.TrimEnd('/')}{relativePath}";

        for (var attempt = 0; attempt <= MaxRateLimitRetries; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("X-Token", apiKey);

            using var response = await client.SendAsync(request, ct);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                var waitSeconds = GetRetryAfterSeconds(response);
                logger.LogWarning(
                    "SmartOLT HTTP 429 on {Path}. Waiting {Seconds}s before retry.",
                    relativePath,
                    waitSeconds);
                if (attempt == MaxRateLimitRetries)
                {
                    throw new HttpRequestException($"SmartOLT rate limit exceeded on {relativePath}.");
                }

                await Task.Delay(TimeSpan.FromSeconds(waitSeconds), ct);
                continue;
            }

            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                logger.LogWarning("SmartOLT HTTP 403 on {Path}.", relativePath);
                return null;
            }

            if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
            {
                logger.LogWarning("SmartOLT HTTP 503 on {Path}.", relativePath);
                return null;
            }

            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            return await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        }

        return null;
    }

    private static int GetRetryAfterSeconds(HttpResponseMessage response)
    {
        if (response.Headers.RetryAfter?.Delta is { } delta)
        {
            return Math.Clamp((int)Math.Ceiling(delta.TotalSeconds), 1, 60);
        }

        return 10;
    }

    private static string ReadString(JsonElement el, string prop) =>
        ReadNullableString(el, prop) ?? string.Empty;

    private static string? ReadNullableString(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var val) || val.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return val.ValueKind == JsonValueKind.String ? val.GetString() : val.ToString();
    }

    private static double? ReadDouble(JsonElement el, string prop)
    {
        var txt = ReadNullableString(el, prop);
        if (string.IsNullOrWhiteSpace(txt))
        {
            return null;
        }

        return double.TryParse(txt, NumberStyles.Float, CultureInfo.InvariantCulture, out var num)
            ? num
            : null;
    }

    private static int? ReadInt(JsonElement el, string prop)
    {
        var txt = ReadNullableString(el, prop);
        if (string.IsNullOrWhiteSpace(txt))
        {
            return null;
        }

        return int.TryParse(txt, NumberStyles.Integer, CultureInfo.InvariantCulture, out var num)
            ? num
            : null;
    }

    private static double? ParseDbm(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Trim() == "-")
        {
            return null;
        }

        var cleaned = raw.Replace("dBm", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        return double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out var val)
            ? val
            : null;
    }

    private static OnuStatus ParseStatus(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return OnuStatus.Offline;
        }

        return raw.Trim().ToLowerInvariant() switch
        {
            "online" => OnuStatus.Online,
            "los" => OnuStatus.Los,
            "power fail" or "powerfail" => OnuStatus.PowerFail,
            _ => OnuStatus.Offline
        };
    }

    private static DateTime ParseUtcDate(string? raw)
    {
        if (!string.IsNullOrWhiteSpace(raw) &&
            DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
        {
            return parsed.ToUniversalTime();
        }

        return DateTime.UtcNow;
    }
}
