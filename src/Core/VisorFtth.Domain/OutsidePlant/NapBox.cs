using VisorFtth.Domain.Common;

namespace VisorFtth.Domain.OutsidePlant;

public enum EnclosureType
{
    Nap = 1,
    Mufla = 2,
    CajaEmpalme = 3
}

public enum PhysicalCapacityStatus
{
    ConEspacio = 1,
    AlLimite = 2,
    Saturada = 3
}

public enum FiberStrandStatus
{
    Libre = 1,
    Ocupado = 2,
    Reservado = 3,
    Danado = 4
}

public enum FieldPhotoCategory
{
    Interior = 1,
    Exterior = 2,
    Etiqueta = 3
}

public enum TopologyNodeType
{
    Olt = 1,
    Cabinet = 2,
    Mufla = 3,
    NapBox = 4
}

public sealed class NapBox : TenantEntity
{
    public string SmartOltOdbId { get; set; } = string.Empty;
    public string? ExternalId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ZoneId { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int PortCapacity { get; set; } = 8;
    public string? FieldNote { get; set; }
    public bool IsManual { get; set; }
    public EnclosureType EnclosureType { get; set; } = EnclosureType.Nap;
    public PhysicalCapacityStatus PhysicalCapacityStatus { get; set; } = PhysicalCapacityStatus.ConEspacio;
    public int? FreePassThroughStrands { get; set; }
    public string? PassThroughNote { get; set; }
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;

    public void UpdatePortCapacity(int newCapacity)
    {
        if (newCapacity is not (4 or 8 or 16 or 32))
        {
            throw new ArgumentOutOfRangeException(nameof(newCapacity), "La capacidad debe ser 4, 8, 16 o 32 puertos.");
        }

        PortCapacity = newCapacity;
        UpdatedUtc = DateTime.UtcNow;
    }

    public void UpdateDetails(string name, string zoneName, int portCapacity, string? fieldNote)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre de la caja NAP es obligatorio.", nameof(name));
        }

        UpdatePortCapacity(portCapacity);
        Name = name.Trim();
        ZoneName = string.IsNullOrWhiteSpace(zoneName) ? "General" : zoneName.Trim();
        FieldNote = string.IsNullOrWhiteSpace(fieldNote) ? null : fieldNote.Trim();
        UpdatedUtc = DateTime.UtcNow;
    }

    public void UpdateLocation(double latitude, double longitude)
    {
        if (latitude is < -90 or > 90 || longitude is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(latitude), "Las coordenadas están fuera de rango.");
        }

        Latitude = Math.Round(latitude, 6);
        Longitude = Math.Round(longitude, 6);
        UpdatedUtc = DateTime.UtcNow;
    }

    public void UpdateTechnicalSheet(
        EnclosureType enclosureType,
        PhysicalCapacityStatus physicalStatus,
        int? freePassThroughStrands,
        string? passThroughNote)
    {
        if (freePassThroughStrands is < 0 or > 288)
        {
            throw new ArgumentOutOfRangeException(
                nameof(freePassThroughStrands),
                "La cantidad de hilos de paso debe estar entre 0 y 288.");
        }

        EnclosureType = enclosureType;
        PhysicalCapacityStatus = physicalStatus;
        FreePassThroughStrands = freePassThroughStrands;
        PassThroughNote = string.IsNullOrWhiteSpace(passThroughNote) ? null : passThroughNote.Trim();
        UpdatedUtc = DateTime.UtcNow;
    }
}

public sealed class NapInternalSplitter : TenantEntity
{
    public Guid NapBoxId { get; set; }
    public string SplitterType { get; set; } = "1:8";
    public int OutputCount { get; set; } = 8;
    public string? TrunkFiberConnection { get; set; }
    public string? Note { get; set; }
}

public sealed class DistributionCabinet : TenantEntity
{
    public string SmartOltCabinetId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Note { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public sealed class FiberRoute : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public int StrandCount { get; set; } = 24;
    public string RouteType { get; set; } = "Troncal";
    public TopologyNodeType? OriginNodeType { get; set; }
    public Guid? OriginNodeId { get; set; }
    public TopologyNodeType? TargetNodeType { get; set; }
    public Guid? TargetNodeId { get; set; }
    public int? UsedStrandCount { get; set; }
    public string? ParentCableReference { get; set; }
    public string CoordinatesJson { get; set; } = "[]";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public bool IsLinked =>
        OriginNodeType.HasValue &&
        OriginNodeId.HasValue &&
        TargetNodeType.HasValue &&
        TargetNodeId.HasValue;

    public static string NormalizeRouteType(string? rawRouteType)
    {
        if (string.IsNullOrWhiteSpace(rawRouteType))
        {
            return "Distribucion";
        }

        return rawRouteType.Trim().Equals("Troncal", StringComparison.OrdinalIgnoreCase)
            ? "Troncal"
            : "Distribucion";
    }

    public static void ValidateTopology(
        string routeType,
        int strandCount,
        TopologyNodeType originType,
        Guid originId,
        TopologyNodeType targetType,
        Guid targetId)
    {
        if (originId == Guid.Empty || targetId == Guid.Empty)
        {
            throw new ArgumentException("Debes seleccionar un nodo de origen y un nodo de destino válidos.");
        }

        if (originType == targetType && originId == targetId)
        {
            throw new ArgumentException("El nodo de origen y el nodo de destino no pueden ser el mismo.");
        }

        if (targetType == TopologyNodeType.Olt)
        {
            throw new ArgumentException("Una OLT no puede ser el destino de un cable de planta externa.");
        }

        var normalized = NormalizeRouteType(routeType);

        if (normalized == "Troncal")
        {
            if (strandCount is not (24 or 48 or 96))
            {
                throw new ArgumentException("Un cable Troncal debe tener un calibre estándar de 24H, 48H o 96H.");
            }

            if (originType == TopologyNodeType.NapBox)
            {
                throw new ArgumentException("Una caja NAP no puede ser el origen de un cable Troncal.");
            }

            if (targetType == TopologyNodeType.NapBox)
            {
                throw new ArgumentException("Un cable Troncal debe terminar en un Gabinete o Mufla, no directamente en una caja NAP.");
            }

            return;
        }

        if (strandCount is not (12 or 24))
        {
            throw new ArgumentException("Un cable de Distribución debe tener un calibre estándar de 12H o 24H.");
        }

        if (originType == TopologyNodeType.Olt)
        {
            throw new ArgumentException("Un cable de Distribución no debe salir directamente de una OLT; usa un cable Troncal hacia un Gabinete o Mufla.");
        }

        if (targetType == TopologyNodeType.Cabinet)
        {
            throw new ArgumentException("Un cable de Distribución debe terminar en una caja NAP o en una Mufla.");
        }
    }
}

public sealed class FiberStrand : TenantEntity
{
    private static readonly string[] Tia598Colors =
    [
        "Azul",
        "Naranja",
        "Verde",
        "Marrón",
        "Gris",
        "Blanco",
        "Rojo",
        "Negro",
        "Amarillo",
        "Violeta",
        "Rosa",
        "Aqua"
    ];

    public Guid FiberRouteId { get; set; }
    public int StrandNumber { get; set; }
    public int BufferTubeNumber { get; set; }
    public string ColorName { get; set; } = "Azul";
    public FiberStrandStatus Status { get; set; } = FiberStrandStatus.Libre;
    public string? UsedByNote { get; set; }

    public static List<FiberStrand> GenerateStandardStrands(Guid tenantId, Guid fiberRouteId, int strandCount)
    {
        var count = Math.Clamp(strandCount, 1, 144);
        var result = new List<FiberStrand>(count);
        for (var i = 1; i <= count; i++)
        {
            var tubeNumber = ((i - 1) / 12) + 1;
            var color = Tia598Colors[(i - 1) % 12];
            result.Add(new FiberStrand
            {
                TenantId = tenantId,
                FiberRouteId = fiberRouteId,
                StrandNumber = i,
                BufferTubeNumber = tubeNumber,
                ColorName = color,
                Status = FiberStrandStatus.Libre
            });
        }

        return result;
    }
}

public sealed class CableReserve : TenantEntity
{
    public string Label { get; set; } = string.Empty;
    public int LengthMeters { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? Note { get; set; }
    public DateTime RecordedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FieldPhoto : TenantEntity
{
    public Guid NapBoxId { get; set; }
    public FieldPhotoCategory Category { get; set; } = FieldPhotoCategory.Interior;
    public string FileName { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = "image/webp";
    public long SizeBytes { get; set; }
    public string? Note { get; set; }
    public Guid? UploadedByUserId { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
