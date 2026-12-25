using VisorFtth.Domain.Common;

namespace VisorFtth.Domain.OpticalNetwork;

public enum OnuStatus
{
    Online = 1,
    Los = 2,
    PowerFail = 3,
    Offline = 4
}

public enum OutageCause
{
    None = 0,
    FiberCutLos = 1,
    PowerOutage = 2,
    UnknownOffline = 3
}

public enum SignalQuality
{
    Unknown = 0,
    Optimal = 1,
    Attenuated = 2,
    Critical = 3
}

public sealed class Olt : TenantEntity
{
    public string SmartOltId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string HardwareVersion { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public bool SubscriptionExpired { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public sealed class Onu : TenantEntity
{
    public string UniqueExternalId { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string SmartOltOltId { get; set; } = string.Empty;
    public string OltName { get; set; } = string.Empty;
    public string Board { get; set; } = string.Empty;
    public string Port { get; set; } = string.Empty;
    public string OnuIndex { get; set; } = string.Empty;
    public string? SmartOltOdbId { get; set; }
    public string? OdbName { get; set; }
    public int? OdbPort { get; set; }
    public string? SealNumber { get; set; }
    public OnuStatus Status { get; set; } = OnuStatus.Online;
    public SignalQuality SignalQuality { get; set; } = SignalQuality.Optimal;
    public double? Signal1310Dbm { get; set; }
    public double? Signal1490Dbm { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateTime LastStatusChangeUtc { get; set; } = DateTime.UtcNow;

    public static SignalQuality ClassifySignal(
        double? signal1310Dbm,
        double? signal1490Dbm = null,
        double optimalMinDbm = -24.0,
        double attenuatedMinDbm = -27.5)
    {
        double? worstDbm = (signal1310Dbm, signal1490Dbm) switch
        {
            (not null, not null) => Math.Min(signal1310Dbm.Value, signal1490Dbm.Value),
            (not null, null) => signal1310Dbm.Value,
            (null, not null) => signal1490Dbm.Value,
            _ => null
        };

        if (worstDbm is null)
        {
            return SignalQuality.Unknown;
        }

        if (worstDbm.Value >= optimalMinDbm)
        {
            return SignalQuality.Optimal;
        }

        if (worstDbm.Value >= attenuatedMinDbm)
        {
            return SignalQuality.Attenuated;
        }

        return SignalQuality.Critical;
    }
}

public sealed class OnuSignalHistory : TenantEntity
{
    public Guid OnuId { get; set; }
    public double? Signal1310Dbm { get; set; }
    public double? Signal1490Dbm { get; set; }
    public DateTime RecordedUtc { get; set; } = DateTime.UtcNow;
}
