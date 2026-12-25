using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VisorFtth.Application.Common;
using VisorFtth.Application.TenantAdministration;
using VisorFtth.Domain.Monitoring;

namespace VisorFtth.Infrastructure.Notifications;

public sealed class WebhookOutageNotifier(
    IServiceScopeFactory scopeFactory,
    IHttpClientFactory httpClientFactory,
    ILogger<WebhookOutageNotifier> logger) : IWebhookOutageNotifier
{
    public async Task SendOutageEventAsync(
        string eventType,
        MassOutageAlert alert,
        CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IFtthRepository>();
        var integration = await repo.GetTenantIntegrationAsync(alert.TenantId, ct);

        if (integration is null || string.IsNullOrWhiteSpace(integration.WebhookUrl))
        {
            return;
        }

        if (!WebhookUrlValidator.TryValidate(integration.WebhookUrl, out var validatedUrl, out _) ||
            string.IsNullOrWhiteSpace(validatedUrl))
        {
            return;
        }

        var payload = new
        {
            @event = eventType,
            tenantId = alert.TenantId,
            alertId = alert.Id,
            scope = alert.Scope,
            referenceId = alert.ReferenceId,
            referenceName = alert.ReferenceName,
            cause = alert.Cause.ToString(),
            affectedOnus = alert.AffectedOnus,
            totalOnus = alert.TotalOnus,
            latitude = alert.Latitude,
            longitude = alert.Longitude,
            detectedUtc = alert.DetectedUtc,
            resolvedUtc = alert.ResolvedUtc
        };

        try
        {
            var client = httpClientFactory.CreateClient("OutageWebhook");
            using var response = await client.PostAsJsonAsync(validatedUrl, payload, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Outage webhook returned HTTP {StatusCode} for tenant {TenantId}.",
                    (int)response.StatusCode,
                    alert.TenantId);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to deliver outage webhook for tenant {TenantId}.", alert.TenantId);
        }
    }
}
