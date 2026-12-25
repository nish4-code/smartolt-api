using VisorFtth.Application.Common;
using VisorFtth.Domain.Tenants;

namespace VisorFtth.Application.TenantAdministration;

public sealed record TenantConfigDto(
    Guid TenantId,
    string IspName,
    string Subdomain,
    int DefaultNapPortCapacity,
    string SmartOltBaseUrl,
    bool HasSmartOltApiKey,
    bool UseLocalMock,
    string? TelegramChatId,
    bool HasTelegramBotToken,
    string? WebhookUrl,
    DateTime? LastSyncUtc);

public sealed record UpdateTenantConfigRequest(
    string IspName,
    int DefaultNapPortCapacity,
    string SmartOltBaseUrl,
    string? SmartOltApiKey,
    bool UseLocalMock,
    string? TelegramBotToken,
    string? TelegramChatId,
    string? WebhookUrl);

public sealed record UpdateTenantConfigOutcome(
    bool Success,
    TenantConfigDto? Config,
    string? ErrorMessage);

public sealed record TestSmartOltConnectionRequest(
    string? SmartOltBaseUrl,
    string? SmartOltApiKey);

public static class SmartOltUrlValidator
{
    private const string AllowedDomainSuffix = ".smartolt.com";

    public static bool TryValidate(string? rawUrl, out string normalizedUrl, out string? errorMessage)
    {
        normalizedUrl = string.Empty;

        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            errorMessage = "Debes indicar la URL base de SmartOLT (https://<subdominio>.smartolt.com).";
            return false;
        }

        var trimmed = rawUrl.Trim().TrimEnd('/');
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            errorMessage = "La URL base de SmartOLT no tiene un formato válido.";
            return false;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = "La URL de SmartOLT debe usar el protocolo seguro https://.";
            return false;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo) || !uri.IsDefaultPort)
        {
            errorMessage = "La URL de SmartOLT no permite credenciales embebidas ni puertos personalizados.";
            return false;
        }

        if (uri.HostNameType != UriHostNameType.Dns)
        {
            errorMessage = "No se permiten direcciones IP en la URL de SmartOLT.";
            return false;
        }

        var host = uri.Host.ToLowerInvariant();
        if (host == "localhost" ||
            host.EndsWith(".local", StringComparison.Ordinal) ||
            host.EndsWith(".internal", StringComparison.Ordinal))
        {
            errorMessage = "No se permiten hosts locales o internos en la URL de SmartOLT.";
            return false;
        }

        if (!host.EndsWith(AllowedDomainSuffix, StringComparison.Ordinal) ||
            host.Length <= AllowedDomainSuffix.Length)
        {
            errorMessage = "La URL de SmartOLT debe pertenecer a un dominio *.smartolt.com.";
            return false;
        }

        var subdomain = host[..^AllowedDomainSuffix.Length];
        if (string.IsNullOrWhiteSpace(subdomain) || subdomain.StartsWith('.') || subdomain.EndsWith('.'))
        {
            errorMessage = "El subdominio de SmartOLT no es válido.";
            return false;
        }

        normalizedUrl = $"https://{host}";
        errorMessage = null;
        return true;
    }
}

public static class WebhookUrlValidator
{
    public static bool TryValidate(string? rawUrl, out string? normalizedUrl, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            normalizedUrl = null;
            errorMessage = null;
            return true;
        }

        var trimmed = rawUrl.Trim();
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            normalizedUrl = null;
            errorMessage = "La URL del webhook no tiene un formato válido.";
            return false;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            normalizedUrl = null;
            errorMessage = "La URL del webhook debe usar https://.";
            return false;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            normalizedUrl = null;
            errorMessage = "La URL del webhook no permite credenciales embebidas.";
            return false;
        }

        if (uri.HostNameType != UriHostNameType.Dns)
        {
            normalizedUrl = null;
            errorMessage = "No se permiten direcciones IP en la URL del webhook.";
            return false;
        }

        var host = uri.Host.ToLowerInvariant();
        if (host == "localhost" ||
            host.EndsWith(".local", StringComparison.Ordinal) ||
            host.EndsWith(".internal", StringComparison.Ordinal) ||
            !host.Contains('.'))
        {
            normalizedUrl = null;
            errorMessage = "No se permiten hosts locales o internos en la URL del webhook.";
            return false;
        }

        normalizedUrl = uri.ToString();
        errorMessage = null;
        return true;
    }
}

public sealed class TenantAdministrationUseCases(
    IFtthRepository repository,
    ITenantContext tenantContext,
    IEncryptionService encryption,
    ISmartOltGateway smartOltGateway)
{
    public async Task<TenantConfigDto?> GetConfigAsync(CancellationToken ct)
    {
        var tenantId = tenantContext.CurrentTenantId;
        var tenant = await repository.GetTenantAsync(tenantId, ct);
        if (tenant is null)
        {
            return null;
        }

        var integration = await repository.GetTenantIntegrationAsync(tenantId, ct);
        return Map(tenant, integration);
    }

    public async Task<UpdateTenantConfigOutcome> UpdateConfigAsync(
        UpdateTenantConfigRequest request,
        CancellationToken ct)
    {
        var tenantId = tenantContext.CurrentTenantId;
        var tenant = await repository.GetTenantAsync(tenantId, ct);
        if (tenant is null)
        {
            return new UpdateTenantConfigOutcome(false, null, "Tenant no encontrado.");
        }

        var normalizedBaseUrl = string.Empty;
        if (!request.UseLocalMock || !string.IsNullOrWhiteSpace(request.SmartOltBaseUrl))
        {
            if (!SmartOltUrlValidator.TryValidate(request.SmartOltBaseUrl, out normalizedBaseUrl, out var urlError))
            {
                return new UpdateTenantConfigOutcome(false, null, urlError);
            }
        }

        if (!WebhookUrlValidator.TryValidate(request.WebhookUrl, out var normalizedWebhookUrl, out var webhookError))
        {
            return new UpdateTenantConfigOutcome(false, null, webhookError);
        }

        if (!string.IsNullOrWhiteSpace(request.IspName))
        {
            tenant.Name = request.IspName.Trim();
        }

        if (request.DefaultNapPortCapacity is 4 or 8 or 16 or 32)
        {
            tenant.DefaultNapPortCapacity = request.DefaultNapPortCapacity;
        }

        await repository.UpdateTenantAsync(tenant, ct);

        var integration = await repository.GetTenantIntegrationAsync(tenantId, ct)
            ?? new TenantIntegration { TenantId = tenantId };

        integration.SmartOltBaseUrl = normalizedBaseUrl;
        integration.UseLocalMock = request.UseLocalMock;
        integration.TelegramChatId = string.IsNullOrWhiteSpace(request.TelegramChatId)
            ? null
            : request.TelegramChatId.Trim();
        integration.WebhookUrl = normalizedWebhookUrl;

        if (!string.IsNullOrWhiteSpace(request.SmartOltApiKey))
        {
            integration.EncryptedSmartOltApiKey = encryption.Encrypt(request.SmartOltApiKey.Trim());
        }

        if (!string.IsNullOrWhiteSpace(request.TelegramBotToken))
        {
            integration.EncryptedTelegramBotToken = encryption.Encrypt(request.TelegramBotToken.Trim());
        }

        await repository.SaveTenantIntegrationAsync(integration, ct);
        return new UpdateTenantConfigOutcome(true, Map(tenant, integration), null);
    }

    public async Task<SmartOltConnectionTestDto> TestConnectionAsync(
        TestSmartOltConnectionRequest request,
        CancellationToken ct)
    {
        var integration = await repository.GetTenantIntegrationAsync(tenantContext.CurrentTenantId, ct);

        var rawBaseUrl = !string.IsNullOrWhiteSpace(request.SmartOltBaseUrl)
            ? request.SmartOltBaseUrl.Trim()
            : integration?.SmartOltBaseUrl ?? string.Empty;

        if (!SmartOltUrlValidator.TryValidate(rawBaseUrl, out var validatedBaseUrl, out var urlError))
        {
            return new SmartOltConnectionTestDto(
                false,
                0,
                0,
                0,
                urlError ?? "URL base de SmartOLT inválida.");
        }

        var apiKey = !string.IsNullOrWhiteSpace(request.SmartOltApiKey)
            ? request.SmartOltApiKey.Trim()
            : !string.IsNullOrWhiteSpace(integration?.EncryptedSmartOltApiKey)
                ? encryption.Decrypt(integration.EncryptedSmartOltApiKey)
                : string.Empty;

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new SmartOltConnectionTestDto(
                false,
                0,
                0,
                0,
                "Debes indicar una API Key de solo lectura de SmartOLT.");
        }

        return await smartOltGateway.TestConnectionAsync(validatedBaseUrl, apiKey, ct);
    }

    private static TenantConfigDto Map(Tenant tenant, TenantIntegration? integration)
    {
        return new TenantConfigDto(
            tenant.Id,
            tenant.Name,
            tenant.Subdomain,
            tenant.DefaultNapPortCapacity,
            integration?.SmartOltBaseUrl ?? string.Empty,
            !string.IsNullOrWhiteSpace(integration?.EncryptedSmartOltApiKey),
            integration?.UseLocalMock ?? true,
            integration?.TelegramChatId,
            !string.IsNullOrWhiteSpace(integration?.EncryptedTelegramBotToken),
            integration?.WebhookUrl,
            integration?.LastSyncUtc);
    }
}
