using VisorFtth.Domain.Common;
using VisorFtth.Domain.OpticalNetwork;

namespace VisorFtth.Domain.Monitoring;

public sealed class MassOutageAlert : TenantEntity
{
    public string Scope { get; set; } = "NAP";
    public string ReferenceId { get; set; } = string.Empty;
    public string ReferenceName { get; set; } = string.Empty;
    public OutageCause Cause { get; set; } = OutageCause.FiberCutLos;
    public int AffectedOnus { get; set; }
    public int TotalOnus { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public bool IsActive { get; set; } = true;
    public bool TelegramNotified { get; set; }
    public DateTime DetectedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedUtc { get; set; }
}
