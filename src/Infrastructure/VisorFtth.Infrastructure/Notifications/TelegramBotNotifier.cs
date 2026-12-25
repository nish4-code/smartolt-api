using System.Globalization;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VisorFtth.Application.Common;
using VisorFtth.Domain.Monitoring;
using VisorFtth.Domain.OpticalNetwork;

namespace VisorFtth.Infrastructure.Notifications;

public sealed class TelegramBotNotifier(
    IServiceScopeFactory scopeFactory,
    IHttpClientFactory httpClientFactory,
    ILogger<TelegramBotNotifier> logger) : ITelegramNotifier
{
    public Task<bool> SendOutageAlertAsync(MassOutageAlert alert, CancellationToken ct)
    {
        var causeLabel = alert.Cause switch
        {
            OutageCause.FiberCutLos => "CORTE DE FIBRA (LOS)",
            OutageCause.PowerOutage => "CORTE ELÉCTRICO (POWER FAIL)",
            _ => "CAÍDA MASIVA (OFFLINE)"
        };

        var location = BuildLocationLine(alert);

        var message =
            $"[Visor FTTH] {causeLabel}\n" +
            $"{alert.Scope}: {alert.ReferenceName}\n" +
            $"Clientes afectados: {alert.AffectedOnus}/{alert.TotalOnus}" +
            location;

        return SendMessageAsync(alert.TenantId, message, "Simulated Telegram alert", ct);
    }

    public Task<bool> SendOutageRecoveryAsync(MassOutageAlert alert, CancellationToken ct)
    {
        var location = BuildLocationLine(alert);
        var message =
            "[Visor FTTH] SERVICIO RESTAURADO\n" +
            $"{alert.Scope}: {alert.ReferenceName}\n" +
            $"Clientes recuperados: {alert.AffectedOnus}/{alert.TotalOnus}" +
            location;

        return SendMessageAsync(alert.TenantId, message, "Simulated Telegram recovery", ct);
    }

    private async Task<bool> SendMessageAsync(
        Guid tenantId,
        string message,
        string simulatedLogPrefix,
        CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IFtthRepository>();
        var encryption = scope.ServiceProvider.GetRequiredService<IEncryptionService>();

        var integration = await repo.GetTenantIntegrationAsync(tenantId, ct);
        if (integration is null ||
            string.IsNullOrWhiteSpace(integration.EncryptedTelegramBotToken) ||
            string.IsNullOrWhiteSpace(integration.TelegramChatId))
        {
            logger.LogWarning("{Prefix}: {Message}", simulatedLogPrefix, message.Replace("\n", " | "));
            return true;
        }

        try
        {
            var token = encryption.Decrypt(integration.EncryptedTelegramBotToken);
            var client = httpClientFactory.CreateClient("TelegramBot");
            var url = $"https://api.telegram.org/bot{token}/sendMessage";
            using var response = await client.PostAsJsonAsync(
                url,
                new { chat_id = integration.TelegramChatId, text = message },
                ct);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Telegram Bot API returned HTTP {StatusCode}.", (int)response.StatusCode);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to send Telegram notification.");
            return false;
        }
    }

    private static string BuildLocationLine(MassOutageAlert alert)
    {
        if (!alert.Latitude.HasValue || !alert.Longitude.HasValue)
        {
            return string.Empty;
        }

        var lat = alert.Latitude.Value.ToString(CultureInfo.InvariantCulture);
        var lng = alert.Longitude.Value.ToString(CultureInfo.InvariantCulture);
        return $"\nUbicación: https://www.openstreetmap.org/?mlat={lat}&mlon={lng}#map=17/{lat}/{lng}";
    }
}
