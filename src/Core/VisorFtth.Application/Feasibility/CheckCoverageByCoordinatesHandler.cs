using VisorFtth.Application.Common;
using VisorFtth.Application.OutsidePlant;
using VisorFtth.Domain.OutsidePlant;

namespace VisorFtth.Application.Feasibility;

public sealed record CoverageCheckRequest(
    double Latitude,
    double Longitude,
    double RadiusMeters = 200);

public sealed record NapFeasibilityCandidateDto(
    Guid NapId,
    string Name,
    string ZoneName,
    double Latitude,
    double Longitude,
    double LinearDistanceMeters,
    double EstimatedDropCableMeters,
    int PortCapacity,
    int FreePorts,
    bool IsFeasible);

public sealed record FeasibilityResultDto(
    bool HasCoverage,
    double QueriedLatitude,
    double QueriedLongitude,
    double RadiusMeters,
    NapFeasibilityCandidateDto? RecommendedNap,
    IReadOnlyList<NapFeasibilityCandidateDto> NearbyNaps);

public sealed record CoverageQueryLogDto(
    Guid Id,
    double Latitude,
    double Longitude,
    double RadiusMeters,
    bool HasCoverage,
    string? RecommendedNapName,
    double? NearestDistanceMeters,
    DateTime QueriedUtc);

public sealed class CheckCoverageByCoordinatesHandler(
    IFtthRepository repository,
    ITenantContext tenantContext)
{
    private const double StreetRouteFactor = 1.24;

    public async Task<FeasibilityResultDto> ExecuteAsync(
        CoverageCheckRequest request,
        CancellationToken ct)
    {
        var queryPoint = new GeoCoordinate(request.Latitude, request.Longitude);
        var naps = await repository.ListNapBoxesAsync(ct);
        var onus = await repository.ListOnusAsync(ct);

        var allWithDistance = naps
            .Where(n => n.Latitude.HasValue && n.Longitude.HasValue)
            .Select(nap =>
            {
                var linearDistance = queryPoint.CalculateDistanceMeters(
                    new GeoCoordinate(nap.Latitude!.Value, nap.Longitude!.Value));
                var occupied = OutsidePlantUseCases.FilterOnusForNap(onus, nap).Count;
                var free = Math.Max(0, nap.PortCapacity - occupied);

                return new NapFeasibilityCandidateDto(
                    nap.Id,
                    nap.Name,
                    nap.ZoneName,
                    nap.Latitude.Value,
                    nap.Longitude.Value,
                    linearDistance,
                    Math.Round(linearDistance * StreetRouteFactor, 1),
                    nap.PortCapacity,
                    free,
                    free > 0);
            })
            .ToList();

        var nearby = allWithDistance
            .Where(c => c.LinearDistanceMeters <= request.RadiusMeters)
            .OrderByDescending(c => c.IsFeasible)
            .ThenBy(c => c.LinearDistanceMeters)
            .ToList();

        var recommended = nearby.FirstOrDefault(c => c.IsFeasible);
        var nearestOverall = allWithDistance
            .OrderBy(c => c.LinearDistanceMeters)
            .FirstOrDefault();

        await repository.AddCoverageQueryLogAsync(
            new CoverageQueryLog
            {
                TenantId = tenantContext.CurrentTenantId,
                Latitude = request.Latitude,
                Longitude = request.Longitude,
                RadiusMeters = request.RadiusMeters,
                HasCoverage = recommended is not null,
                RecommendedNapId = recommended?.NapId,
                RecommendedNapName = recommended?.Name,
                NearestDistanceMeters = nearestOverall?.LinearDistanceMeters,
                QueriedUtc = DateTime.UtcNow
            },
            ct);

        return new FeasibilityResultDto(
            recommended is not null,
            request.Latitude,
            request.Longitude,
            request.RadiusMeters,
            recommended,
            nearby);
    }

    public async Task<IReadOnlyList<CoverageQueryLogDto>> ListUncoveredDemandAsync(
        int limit,
        CancellationToken ct)
    {
        var safeLimit = Math.Clamp(limit, 1, 100);
        var logs = await repository.ListUncoveredQueriesAsync(safeLimit, ct);
        return logs
            .Select(l => new CoverageQueryLogDto(
                l.Id,
                l.Latitude,
                l.Longitude,
                l.RadiusMeters,
                l.HasCoverage,
                l.RecommendedNapName,
                l.NearestDistanceMeters,
                l.QueriedUtc))
            .ToList();
    }
}
