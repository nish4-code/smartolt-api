using VisorFtth.Application.Common;

namespace VisorFtth.Infrastructure.SmartOlt;

public sealed class RoutingSmartOltGateway(
    IFtthRepository repository,
    ITenantContext tenantContext,
    IEncryptionService encryption,
    MockSmartOltGateway mockGateway,
    SmartOltHttpClient httpClient) : ISmartOltGateway
{
    public async Task<IReadOnlyList<SmartOltOltDto>> GetOltsAsync(CancellationToken ct)
    {
        var creds = await ResolveLiveCredentialsAsync(ct);
        return creds is null
            ? await mockGateway.GetOltsAsync(ct)
            : await httpClient.GetOltsAsync(creds.Value.BaseUrl, creds.Value.ApiKey, ct);
    }

    public async Task<IReadOnlyList<SmartOltOdbDto>> GetSplittersAsync(CancellationToken ct)
    {
        var creds = await ResolveLiveCredentialsAsync(ct);
        return creds is null
            ? await mockGateway.GetSplittersAsync(ct)
            : await httpClient.GetSplittersAsync(creds.Value.BaseUrl, creds.Value.ApiKey, ct);
    }

    public async Task<IReadOnlyList<SmartOltCabinetDto>> GetCabinetsAsync(CancellationToken ct)
    {
        var creds = await ResolveLiveCredentialsAsync(ct);
        return creds is null
            ? await mockGateway.GetCabinetsAsync(ct)
            : await httpClient.GetCabinetsAsync(creds.Value.BaseUrl, creds.Value.ApiKey, ct);
    }

    public async Task<IReadOnlyList<SmartOltOnuDto>> GetPaginatedOnusAsync(CancellationToken ct)
    {
        var creds = await ResolveLiveCredentialsAsync(ct);
        return creds is null
            ? await mockGateway.GetPaginatedOnusAsync(ct)
            : await httpClient.GetPaginatedOnusAsync(creds.Value.BaseUrl, creds.Value.ApiKey, ct);
    }

    public async Task<SmartOltLiveSignalDto> QueryLiveOnuSignalAsync(string onuExternalId, CancellationToken ct)
    {
        var creds = await ResolveLiveCredentialsAsync(ct);
        return creds is null
            ? await mockGateway.QueryLiveOnuSignalAsync(onuExternalId, ct)
            : await httpClient.QueryLiveOnuSignalAsync(creds.Value.BaseUrl, creds.Value.ApiKey, onuExternalId, ct);
    }

    public async Task<IReadOnlyList<SmartOltOutagePonDto>> GetOutagePonsAsync(string? oltId, CancellationToken ct)
    {
        var creds = await ResolveLiveCredentialsAsync(ct);
        return creds is null
            ? await mockGateway.GetOutagePonsAsync(oltId, ct)
            : await httpClient.GetOutagePonsAsync(creds.Value.BaseUrl, creds.Value.ApiKey, oltId, ct);
    }

    public async Task<SmartOltEventStreamUrlDto?> GetEventStreamUrlAsync(CancellationToken ct)
    {
        var creds = await ResolveLiveCredentialsAsync(ct);
        return creds is null
            ? null
            : await httpClient.GetEventStreamUrlAsync(creds.Value.BaseUrl, creds.Value.ApiKey, ct);
    }

    public Task<SmartOltConnectionTestDto> TestConnectionAsync(string baseUrl, string apiKey, CancellationToken ct)
    {
        return httpClient.TestConnectionAsync(baseUrl, apiKey, ct);
    }

    private async Task<(string BaseUrl, string ApiKey)?> ResolveLiveCredentialsAsync(CancellationToken ct)
    {
        var integration = await repository.GetTenantIntegrationAsync(tenantContext.CurrentTenantId, ct);
        if (integration is null ||
            integration.UseLocalMock ||
            string.IsNullOrWhiteSpace(integration.SmartOltBaseUrl) ||
            string.IsNullOrWhiteSpace(integration.EncryptedSmartOltApiKey))
        {
            return null;
        }

        var apiKey = encryption.Decrypt(integration.EncryptedSmartOltApiKey);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return null;
        }

        return (integration.SmartOltBaseUrl, apiKey);
    }
}
