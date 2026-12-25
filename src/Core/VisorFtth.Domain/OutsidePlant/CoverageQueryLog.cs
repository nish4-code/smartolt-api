using VisorFtth.Domain.Common;

namespace VisorFtth.Domain.OutsidePlant;

public sealed class CoverageQueryLog : TenantEntity
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double RadiusMeters { get; set; }
    public bool HasCoverage { get; set; }
    public Guid? RecommendedNapId { get; set; }
    public string? RecommendedNapName { get; set; }
    public double? NearestDistanceMeters { get; set; }
    public DateTime QueriedUtc { get; set; } = DateTime.UtcNow;
}
