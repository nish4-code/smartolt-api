using System.Text.Json;
using VisorFtth.Application.Common;
using VisorFtth.Domain.Monitoring;
using VisorFtth.Domain.OpticalNetwork;
using VisorFtth.Domain.OutsidePlant;

namespace VisorFtth.Application.OutsidePlant;

public sealed record NapSummaryDto(
    Guid Id,
    string SmartOltOdbId,
    string? ExternalId,
    string Name,
    string ZoneName,
    double? Latitude,
    double? Longitude,
    int PortCapacity,
    int OccupiedPorts,
    int FreePorts,
    int OnlineOnus,
    int LosOnus,
    int PowerFailOnus,
    int OfflineOnus,
    int UnassignedPortOnus,
    string OperationalState,
    string? FieldNote,
    bool IsManual,
    string EnclosureType);

public sealed record OltSummaryDto(
    Guid Id,
    string SmartOltId,
    string Name,
    string HardwareVersion,
    string IpAddress,
    bool SubscriptionExpired,
    double? Latitude,
    double? Longitude);

public sealed record CabinetSummaryDto(
    Guid Id,
    string Name,
    string? Address,
    string? Note,
    double? Latitude,
    double? Longitude);

public sealed record FiberRouteDto(
    Guid Id,
    string Name,
    int StrandCount,
    string RouteType,
    IReadOnlyList<double[]> Coordinates,
    string? OriginNodeType,
    Guid? OriginNodeId,
    string? OriginNodeName,
    string? TargetNodeType,
    Guid? TargetNodeId,
    string? TargetNodeName,
    int? UsedStrandCount,
    string? ParentCableReference,
    bool IsLinked);

public sealed record CableReserveDto(
    Guid Id,
    string Label,
    int LengthMeters,
    double Latitude,
    double Longitude,
    string? Note,
    DateTime RecordedUtc);

public sealed record NetworkSummaryDto(
    int TotalOlts,
    int ExpiredSubscriptionOlts,
    int TotalNaps,
    int AvailableNaps,
    int FullNaps,
    int TotalOnus,
    int OnlineOnus,
    int LosOnus,
    int PowerFailOnus,
    int ActiveAlerts);

public sealed record OutsidePlantMapDto(
    NetworkSummaryDto Summary,
    IReadOnlyList<OltSummaryDto> Olts,
    IReadOnlyList<NapSummaryDto> NapBoxes,
    IReadOnlyList<CabinetSummaryDto> Cabinets,
    IReadOnlyList<FiberRouteDto> FiberRoutes,
    IReadOnlyList<CableReserveDto> CableReserves,
    IReadOnlyList<MassOutageAlert> ActiveAlerts);

public sealed record NapPortDetailDto(
    int PortNumber,
    bool IsOccupied,
    string? OnuExternalId,
    string? SerialNumber,
    string? CustomerName,
    string? Address,
    string? SealNumber,
    string? Status,
    string? SignalQuality,
    double? Signal1310Dbm,
    double? Signal1490Dbm,
    string? OltName,
    string? PonLocation,
    DateTime? LastStatusChangeUtc);

public sealed record NapPortDiagramDto(
    Guid NapId,
    string Name,
    string? ExternalId,
    string ZoneName,
    double? Latitude,
    double? Longitude,
    int PortCapacity,
    int OccupiedPorts,
    int FreePorts,
    string? FieldNote,
    bool IsManual,
    IReadOnlyList<NapPortDetailDto> Ports,
    IReadOnlyList<NapPortDetailDto> UnassignedPortOnus);

public sealed record CreateNapBoxRequest(
    string Name,
    string ZoneName,
    int PortCapacity,
    double Latitude,
    double Longitude,
    string? FieldNote);

public sealed record UpdateNapBoxRequest(
    string Name,
    string ZoneName,
    int PortCapacity,
    string? FieldNote);

public sealed record UpdateNapLocationRequest(
    double Latitude,
    double Longitude);

public sealed record DeleteNapBoxOutcome(
    bool Success,
    bool NotFound,
    string? ErrorMessage);

public sealed record UpdateNapCapacityRequest(int PortCapacity, string? FieldNote);

public sealed record CreateFiberRouteRequest(
    string Name,
    int StrandCount,
    string RouteType,
    TopologyNodeType OriginNodeType,
    Guid OriginNodeId,
    TopologyNodeType TargetNodeType,
    Guid TargetNodeId,
    int? UsedStrandCount,
    string? ParentCableReference,
    IReadOnlyList<double[]> Coordinates);

public sealed record UpdateFiberRouteTopologyRequest(
    string RouteType,
    int StrandCount,
    TopologyNodeType OriginNodeType,
    Guid OriginNodeId,
    TopologyNodeType TargetNodeType,
    Guid TargetNodeId,
    int? UsedStrandCount,
    string? ParentCableReference);

public sealed record TopologyTraceStepDto(
    string NodeType,
    Guid NodeId,
    string NodeName,
    double? Latitude,
    double? Longitude,
    Guid? RouteId,
    string? RouteName,
    string? RouteType,
    int? StrandCount,
    string? ParentCableReference);

public sealed record TopologyTraceResultDto(
    string TargetNodeType,
    Guid TargetNodeId,
    string TargetNodeName,
    IReadOnlyList<TopologyTraceStepDto> UpstreamChain,
    IReadOnlyList<Guid> HighlightedRouteIds,
    IReadOnlyList<TopologyTraceStepDto> DownstreamNodes);

public sealed record RegisterCableReserveRequest(
    string Label,
    int LengthMeters,
    double Latitude,
    double Longitude,
    string? Note);

public sealed record OnuGeoJsonGeometryDto(
    string Type,
    double[] Coordinates);

public sealed record OnuGeoJsonPropertiesDto(
    Guid Id,
    string ExternalId,
    string SerialNumber,
    string Name,
    string? Address,
    string Status,
    string SignalQuality,
    string MapState,
    double? Signal1310,
    double? Signal1490,
    Guid? NapBoxId,
    string? NapName,
    string OltId,
    string OltName,
    string Board,
    string Port,
    string OnuIndex,
    int? OdbPort,
    string? SealNumber,
    DateTime LastStatusChangeUtc);

public sealed record OnuGeoJsonFeatureDto(
    string Type,
    OnuGeoJsonGeometryDto Geometry,
    OnuGeoJsonPropertiesDto Properties);

public sealed record OnuGeoJsonCollectionDto(
    string Type,
    IReadOnlyList<OnuGeoJsonFeatureDto> Features);

public sealed record OnuDirectoryItemDto(
    Guid Id,
    string ExternalId,
    string SerialNumber,
    string Name,
    string? Address,
    string Status,
    string SignalQuality,
    string MapState,
    double? Signal1310Dbm,
    double? Signal1490Dbm,
    string OltId,
    string OltName,
    string Board,
    string Port,
    string OnuIndex,
    Guid? NapBoxId,
    string? NapName,
    string? NapZone,
    int? OdbPort,
    double? Latitude,
    double? Longitude,
    DateTime LastStatusChangeUtc);

public sealed record PagedOnuDirectoryDto(
    IReadOnlyList<OnuDirectoryItemDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);

public sealed class OutsidePlantUseCases(IFtthRepository repository, ITenantContext tenantContext)
{
    public async Task<OutsidePlantMapDto> GetMapAsync(CancellationToken ct)
    {
        var olts = await repository.ListOltsAsync(ct);
        var naps = await repository.ListNapBoxesAsync(ct);
        var onus = await repository.ListOnusAsync(ct);
        var cabinets = await repository.ListCabinetsAsync(ct);
        var routes = await repository.ListFiberRoutesAsync(ct);
        var reserves = await repository.ListCableReservesAsync(ct);
        var alerts = await repository.ListActiveAlertsAsync(ct);

        var napDtos = naps.Select(nap =>
        {
            var napOnus = FilterOnusForNap(onus, nap);
            var occupied = napOnus.Count;
            var free = Math.Max(0, nap.PortCapacity - occupied);
            var online = napOnus.Count(o => o.Status == OnuStatus.Online);
            var los = napOnus.Count(o => o.Status == OnuStatus.Los);
            var powerFail = napOnus.Count(o => o.Status == OnuStatus.PowerFail);
            var offline = napOnus.Count(o => o.Status == OnuStatus.Offline);
            var unassigned = napOnus.Count(o => o.OdbPort is null or <= 0);
            var state = ResolveNapOperationalState(occupied, free, los, powerFail);

            return new NapSummaryDto(
                nap.Id,
                nap.SmartOltOdbId,
                nap.ExternalId,
                nap.Name,
                nap.ZoneName,
                nap.Latitude,
                nap.Longitude,
                nap.PortCapacity,
                occupied,
                free,
                online,
                los,
                powerFail,
                offline,
                unassigned,
                state,
                nap.FieldNote,
                nap.IsManual,
                nap.EnclosureType.ToString());
        }).ToList();

        var summary = new NetworkSummaryDto(
            olts.Count,
            olts.Count(o => o.SubscriptionExpired),
            napDtos.Count,
            napDtos.Count(n => n.FreePorts > 0),
            napDtos.Count(n => n.FreePorts == 0),
            onus.Count,
            onus.Count(o => o.Status == OnuStatus.Online),
            onus.Count(o => o.Status == OnuStatus.Los),
            onus.Count(o => o.Status == OnuStatus.PowerFail),
            alerts.Count);

        var oltDtos = olts.Select(o => new OltSummaryDto(
            o.Id,
            o.SmartOltId,
            o.Name,
            o.HardwareVersion,
            o.IpAddress,
            o.SubscriptionExpired,
            o.Latitude,
            o.Longitude)).ToList();

        var cabinetDtos = cabinets.Select(c => new CabinetSummaryDto(
            c.Id, c.Name, c.Address, c.Note, c.Latitude, c.Longitude)).ToList();

        var nodeLookup = BuildNodeLookup(olts, cabinets, naps);

        var routeDtos = routes.Select(r => MapFiberRouteDto(r, nodeLookup)).ToList();

        var reserveDtos = reserves.Select(r => new CableReserveDto(
            r.Id, r.Label, r.LengthMeters, r.Latitude, r.Longitude, r.Note, r.RecordedUtc)).ToList();

        return new OutsidePlantMapDto(summary, oltDtos, napDtos, cabinetDtos, routeDtos, reserveDtos, alerts);
    }

    public async Task<OnuGeoJsonCollectionDto> GetOnusGeoJsonAsync(CancellationToken ct)
    {
        var naps = await repository.ListNapBoxesAsync(ct);
        var onus = await repository.ListOnusAsync(ct);

        var napByOdbId = naps
            .Where(n => !string.IsNullOrWhiteSpace(n.SmartOltOdbId))
            .GroupBy(n => n.SmartOltOdbId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var napByName = naps
            .Where(n => !string.IsNullOrWhiteSpace(n.Name))
            .GroupBy(n => n.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var features = new List<OnuGeoJsonFeatureDto>(onus.Count);
        foreach (var onu in onus)
        {
            if (!onu.Latitude.HasValue || !onu.Longitude.HasValue)
            {
                continue;
            }

            NapBox? matchedNap = null;
            if (!string.IsNullOrWhiteSpace(onu.SmartOltOdbId))
            {
                napByOdbId.TryGetValue(onu.SmartOltOdbId, out matchedNap);
            }

            if (matchedNap is null && !string.IsNullOrWhiteSpace(onu.OdbName))
            {
                napByName.TryGetValue(onu.OdbName, out matchedNap);
            }

            var signalQuality = Onu.ClassifySignal(onu.Signal1310Dbm, onu.Signal1490Dbm);
            var mapState = ResolveOnuMapState(onu.Status, signalQuality);

            features.Add(new OnuGeoJsonFeatureDto(
                "Feature",
                new OnuGeoJsonGeometryDto("Point", [onu.Longitude.Value, onu.Latitude.Value]),
                new OnuGeoJsonPropertiesDto(
                    onu.Id,
                    onu.UniqueExternalId,
                    onu.SerialNumber,
                    onu.CustomerName,
                    onu.Address,
                    onu.Status.ToString(),
                    signalQuality.ToString(),
                    mapState,
                    onu.Signal1310Dbm,
                    onu.Signal1490Dbm,
                    matchedNap?.Id,
                    matchedNap?.Name ?? onu.OdbName,
                    onu.SmartOltOltId,
                    onu.OltName,
                    onu.Board,
                    onu.Port,
                    onu.OnuIndex,
                    onu.OdbPort,
                    onu.SealNumber,
                    onu.LastStatusChangeUtc)));
        }

        return new OnuGeoJsonCollectionDto("FeatureCollection", features);
    }

    private static string ResolveOnuMapState(OnuStatus status, SignalQuality signalQuality)
    {
        if (status == OnuStatus.Los)
        {
            return "Los";
        }

        if (status == OnuStatus.PowerFail)
        {
            return "PowerFail";
        }

        if (status == OnuStatus.Offline)
        {
            return "Offline";
        }

        if (signalQuality is SignalQuality.Attenuated or SignalQuality.Critical)
        {
            return "Degraded";
        }

        return "Online";
    }

    public async Task<NapPortDiagramDto?> GetNapPortDiagramAsync(Guid napId, CancellationToken ct)
    {
        var nap = await repository.GetNapBoxByIdAsync(napId, ct);
        if (nap is null)
        {
            return null;
        }

        var onus = await repository.ListOnusAsync(ct);
        var napOnus = FilterOnusForNap(onus, nap);

        var byPort = napOnus
            .Where(o => o.OdbPort is > 0 && o.OdbPort <= nap.PortCapacity)
            .GroupBy(o => o.OdbPort!.Value)
            .ToDictionary(g => g.Key, g => g.First());

        var ports = new List<NapPortDetailDto>(nap.PortCapacity);
        for (var i = 1; i <= nap.PortCapacity; i++)
        {
            if (byPort.TryGetValue(i, out var onu))
            {
                ports.Add(MapOccupiedPort(i, onu));
            }
            else
            {
                ports.Add(new NapPortDetailDto(
                    i, false, null, null, null, null, null, null, null, null, null, null, null, null));
            }
        }

        var unassigned = napOnus
            .Where(o => o.OdbPort is null or <= 0 || o.OdbPort > nap.PortCapacity)
            .Select(o => MapOccupiedPort(0, o))
            .ToList();

        var occupied = napOnus.Count;
        var free = Math.Max(0, nap.PortCapacity - occupied);

        return new NapPortDiagramDto(
            nap.Id,
            nap.Name,
            nap.ExternalId,
            nap.ZoneName,
            nap.Latitude,
            nap.Longitude,
            nap.PortCapacity,
            occupied,
            free,
            nap.FieldNote,
            nap.IsManual,
            ports,
            unassigned);
    }

    public async Task<NapPortDiagramDto> CreateNapBoxAsync(
        CreateNapBoxRequest request,
        CancellationToken ct)
    {
        var nap = new NapBox
        {
            TenantId = tenantContext.CurrentTenantId,
            SmartOltOdbId = $"MANUAL-{Guid.NewGuid():N}",
            ZoneId = "manual",
            IsManual = true
        };

        nap.UpdateDetails(request.Name, request.ZoneName, request.PortCapacity, request.FieldNote);
        nap.UpdateLocation(request.Latitude, request.Longitude);

        await repository.AddNapBoxAsync(nap, ct);
        return (await GetNapPortDiagramAsync(nap.Id, ct))!;
    }

    public async Task<NapPortDiagramDto?> UpdateNapBoxAsync(
        Guid napId,
        UpdateNapBoxRequest request,
        CancellationToken ct)
    {
        var nap = await repository.GetNapBoxByIdAsync(napId, ct);
        if (nap is null)
        {
            return null;
        }

        nap.UpdateDetails(request.Name, request.ZoneName, request.PortCapacity, request.FieldNote);
        await repository.UpdateNapBoxAsync(nap, ct);
        return await GetNapPortDiagramAsync(napId, ct);
    }

    public async Task<NapPortDiagramDto?> UpdateNapLocationAsync(
        Guid napId,
        UpdateNapLocationRequest request,
        CancellationToken ct)
    {
        var nap = await repository.GetNapBoxByIdAsync(napId, ct);
        if (nap is null)
        {
            return null;
        }

        nap.UpdateLocation(request.Latitude, request.Longitude);
        await repository.UpdateNapBoxAsync(nap, ct);
        return await GetNapPortDiagramAsync(napId, ct);
    }

    public async Task<DeleteNapBoxOutcome> DeleteNapBoxAsync(Guid napId, CancellationToken ct)
    {
        var nap = await repository.GetNapBoxByIdAsync(napId, ct);
        if (nap is null)
        {
            return new DeleteNapBoxOutcome(false, true, "Caja NAP no encontrada.");
        }

        var onus = await repository.ListOnusAsync(ct);
        var assignedCount = FilterOnusForNap(onus, nap).Count;
        if (assignedCount > 0)
        {
            return new DeleteNapBoxOutcome(
                false,
                false,
                $"No se puede eliminar {nap.Name} porque tiene {assignedCount} cliente(s) conectado(s).");
        }

        await repository.DeleteNapBoxAsync(nap, ct);
        return new DeleteNapBoxOutcome(true, false, null);
    }

    public async Task<NapPortDiagramDto?> UpdateNapCapacityAsync(
        Guid napId,
        UpdateNapCapacityRequest request,
        CancellationToken ct)
    {
        var nap = await repository.GetNapBoxByIdAsync(napId, ct);
        if (nap is null)
        {
            return null;
        }

        nap.UpdatePortCapacity(request.PortCapacity);
        if (request.FieldNote is not null)
        {
            nap.FieldNote = request.FieldNote;
        }

        await repository.UpdateNapBoxAsync(nap, ct);
        return await GetNapPortDiagramAsync(napId, ct);
    }

    public async Task<FiberRouteDto> CreateFiberRouteAsync(CreateFiberRouteRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ArgumentException("El nombre de la ruta de fibra es obligatorio.");
        }

        var normalizedRouteType = FiberRoute.NormalizeRouteType(request.RouteType);
        FiberRoute.ValidateTopology(
            normalizedRouteType,
            request.StrandCount,
            request.OriginNodeType,
            request.OriginNodeId,
            request.TargetNodeType,
            request.TargetNodeId);

        var originNode = await ResolveNodeAsync(request.OriginNodeType, request.OriginNodeId, ct)
            ?? throw new ArgumentException("El nodo de origen seleccionado no existe en este tenant.");
        var targetNode = await ResolveNodeAsync(request.TargetNodeType, request.TargetNodeId, ct)
            ?? throw new ArgumentException("El nodo de destino seleccionado no existe en este tenant.");

        var coordinates = request.Coordinates.ToList();
        if (coordinates.Count < 2 &&
            originNode.Latitude.HasValue && originNode.Longitude.HasValue &&
            targetNode.Latitude.HasValue && targetNode.Longitude.HasValue)
        {
            coordinates =
            [
                [originNode.Longitude.Value, originNode.Latitude.Value],
                [targetNode.Longitude.Value, targetNode.Latitude.Value]
            ];
        }

        if (coordinates.Count < 2)
        {
            throw new ArgumentException("La ruta de fibra debe contener al menos 2 coordenadas.");
        }

        var route = new FiberRoute
        {
            TenantId = tenantContext.CurrentTenantId,
            Name = request.Name.Trim(),
            StrandCount = request.StrandCount,
            RouteType = normalizedRouteType,
            OriginNodeType = request.OriginNodeType,
            OriginNodeId = request.OriginNodeId,
            TargetNodeType = request.TargetNodeType,
            TargetNodeId = request.TargetNodeId,
            UsedStrandCount = request.UsedStrandCount,
            ParentCableReference = string.IsNullOrWhiteSpace(request.ParentCableReference)
                ? null
                : request.ParentCableReference.Trim(),
            CoordinatesJson = JsonSerializer.Serialize(coordinates),
            CreatedUtc = DateTime.UtcNow
        };

        await repository.AddFiberRouteAsync(route, ct);
        var generatedStrands = FiberStrand.GenerateStandardStrands(
            tenantContext.CurrentTenantId,
            route.Id,
            route.StrandCount);
        await repository.AddFiberStrandsAsync(generatedStrands, ct);

        return new FiberRouteDto(
            route.Id,
            route.Name,
            route.StrandCount,
            route.RouteType,
            coordinates,
            route.OriginNodeType?.ToString(),
            route.OriginNodeId,
            originNode.Name,
            route.TargetNodeType?.ToString(),
            route.TargetNodeId,
            targetNode.Name,
            route.UsedStrandCount,
            route.ParentCableReference,
            route.IsLinked);
    }

    public async Task<FiberRouteDto?> UpdateFiberRouteTopologyAsync(
        Guid routeId,
        UpdateFiberRouteTopologyRequest request,
        CancellationToken ct)
    {
        var route = await repository.GetFiberRouteByIdAsync(routeId, ct);
        if (route is null)
        {
            return null;
        }

        var normalizedRouteType = FiberRoute.NormalizeRouteType(request.RouteType);
        FiberRoute.ValidateTopology(
            normalizedRouteType,
            request.StrandCount,
            request.OriginNodeType,
            request.OriginNodeId,
            request.TargetNodeType,
            request.TargetNodeId);

        var originNode = await ResolveNodeAsync(request.OriginNodeType, request.OriginNodeId, ct)
            ?? throw new ArgumentException("El nodo de origen seleccionado no existe en este tenant.");
        var targetNode = await ResolveNodeAsync(request.TargetNodeType, request.TargetNodeId, ct)
            ?? throw new ArgumentException("El nodo de destino seleccionado no existe en este tenant.");

        route.RouteType = normalizedRouteType;
        route.StrandCount = request.StrandCount;
        route.OriginNodeType = request.OriginNodeType;
        route.OriginNodeId = request.OriginNodeId;
        route.TargetNodeType = request.TargetNodeType;
        route.TargetNodeId = request.TargetNodeId;
        route.UsedStrandCount = request.UsedStrandCount;
        route.ParentCableReference = string.IsNullOrWhiteSpace(request.ParentCableReference)
            ? null
            : request.ParentCableReference.Trim();

        await repository.UpdateFiberRouteAsync(route, ct);

        return new FiberRouteDto(
            route.Id,
            route.Name,
            route.StrandCount,
            route.RouteType,
            JsonSerializer.Deserialize<List<double[]>>(route.CoordinatesJson) ?? [],
            route.OriginNodeType?.ToString(),
            route.OriginNodeId,
            originNode.Name,
            route.TargetNodeType?.ToString(),
            route.TargetNodeId,
            targetNode.Name,
            route.UsedStrandCount,
            route.ParentCableReference,
            route.IsLinked);
    }

    public async Task<TopologyTraceResultDto?> TraceNodeTopologyAsync(
        TopologyNodeType nodeType,
        Guid nodeId,
        CancellationToken ct)
    {
        var olts = await repository.ListOltsAsync(ct);
        var cabinets = await repository.ListCabinetsAsync(ct);
        var naps = await repository.ListNapBoxesAsync(ct);
        var routes = await repository.ListFiberRoutesAsync(ct);

        var lookup = BuildNodeLookup(olts, cabinets, naps);
        var startKey = BuildNodeKey(nodeType, nodeId);
        if (!lookup.TryGetValue(startKey, out var startNode))
        {
            if (nodeType is TopologyNodeType.NapBox or TopologyNodeType.Mufla)
            {
                var altType = nodeType == TopologyNodeType.NapBox
                    ? TopologyNodeType.Mufla
                    : TopologyNodeType.NapBox;
                if (lookup.TryGetValue(BuildNodeKey(altType, nodeId), out startNode))
                {
                    nodeType = altType;
                }
            }
        }

        if (startNode is null)
        {
            return null;
        }

        var upstreamReverse = new List<TopologyTraceStepDto>();
        var highlightedRoutes = new List<Guid>();
        var visitedUp = new HashSet<Guid> { nodeId };

        var currentId = nodeId;
        var currentType = nodeType;
        var currentNode = startNode;

        while (true)
        {
            var incomingRoute = routes.FirstOrDefault(r =>
                r.IsLinked &&
                r.TargetNodeId == currentId &&
                r.OriginNodeId.HasValue &&
                r.OriginNodeType.HasValue);

            if (incomingRoute is null)
            {
                upstreamReverse.Add(new TopologyTraceStepDto(
                    currentType.ToString(),
                    currentId,
                    currentNode.Name,
                    currentNode.Latitude,
                    currentNode.Longitude,
                    null,
                    null,
                    null,
                    null,
                    null));
                break;
            }

            upstreamReverse.Add(new TopologyTraceStepDto(
                currentType.ToString(),
                currentId,
                currentNode.Name,
                currentNode.Latitude,
                currentNode.Longitude,
                incomingRoute.Id,
                incomingRoute.Name,
                incomingRoute.RouteType,
                incomingRoute.StrandCount,
                incomingRoute.ParentCableReference));

            highlightedRoutes.Add(incomingRoute.Id);

            var parentId = incomingRoute.OriginNodeId!.Value;
            var parentType = incomingRoute.OriginNodeType!.Value;
            if (!visitedUp.Add(parentId))
            {
                break;
            }

            if (!TryResolveFromLookup(lookup, parentType, parentId, out var parentNode))
            {
                break;
            }

            currentId = parentId;
            currentType = parentType;
            currentNode = parentNode;
        }

        upstreamReverse.Reverse();

        var downstream = new List<TopologyTraceStepDto>();
        var visitedDown = new HashSet<Guid> { nodeId };
        var queue = new Queue<Guid>();
        queue.Enqueue(nodeId);

        while (queue.Count > 0)
        {
            var parentId = queue.Dequeue();
            var outgoing = routes.Where(r => r.IsLinked && r.OriginNodeId == parentId && r.TargetNodeId.HasValue);
            foreach (var edge in outgoing)
            {
                var childId = edge.TargetNodeId!.Value;
                var childType = edge.TargetNodeType!.Value;
                if (!visitedDown.Add(childId))
                {
                    continue;
                }

                if (TryResolveFromLookup(lookup, childType, childId, out var childNode))
                {
                    downstream.Add(new TopologyTraceStepDto(
                        childType.ToString(),
                        childId,
                        childNode.Name,
                        childNode.Latitude,
                        childNode.Longitude,
                        edge.Id,
                        edge.Name,
                        edge.RouteType,
                        edge.StrandCount,
                        edge.ParentCableReference));
                    queue.Enqueue(childId);
                }
            }
        }

        return new TopologyTraceResultDto(
            nodeType.ToString(),
            nodeId,
            startNode.Name,
            upstreamReverse,
            highlightedRoutes,
            downstream);
    }

    private sealed record ResolvedNodeInfo(string Name, double? Latitude, double? Longitude);

    private async Task<ResolvedNodeInfo?> ResolveNodeAsync(
        TopologyNodeType nodeType,
        Guid nodeId,
        CancellationToken ct)
    {
        if (nodeType == TopologyNodeType.Olt)
        {
            var olt = await repository.GetOltByIdAsync(nodeId, ct);
            return olt is null ? null : new ResolvedNodeInfo(olt.Name, olt.Latitude, olt.Longitude);
        }

        if (nodeType == TopologyNodeType.Cabinet)
        {
            var cabinet = await repository.GetCabinetByIdAsync(nodeId, ct);
            return cabinet is null ? null : new ResolvedNodeInfo(cabinet.Name, cabinet.Latitude, cabinet.Longitude);
        }

        var nap = await repository.GetNapBoxByIdAsync(nodeId, ct);
        return nap is null ? null : new ResolvedNodeInfo(nap.Name, nap.Latitude, nap.Longitude);
    }

    private static Dictionary<string, ResolvedNodeInfo> BuildNodeLookup(
        IReadOnlyList<Olt> olts,
        IReadOnlyList<DistributionCabinet> cabinets,
        IReadOnlyList<NapBox> naps)
    {
        var map = new Dictionary<string, ResolvedNodeInfo>(StringComparer.OrdinalIgnoreCase);

        foreach (var o in olts)
        {
            map[BuildNodeKey(TopologyNodeType.Olt, o.Id)] = new ResolvedNodeInfo(o.Name, o.Latitude, o.Longitude);
        }

        foreach (var c in cabinets)
        {
            map[BuildNodeKey(TopologyNodeType.Cabinet, c.Id)] = new ResolvedNodeInfo(c.Name, c.Latitude, c.Longitude);
        }

        foreach (var n in naps)
        {
            var info = new ResolvedNodeInfo(n.Name, n.Latitude, n.Longitude);
            map[BuildNodeKey(TopologyNodeType.NapBox, n.Id)] = info;
            map[BuildNodeKey(TopologyNodeType.Mufla, n.Id)] = info;
        }

        return map;
    }

    private static bool TryResolveFromLookup(
        Dictionary<string, ResolvedNodeInfo> lookup,
        TopologyNodeType type,
        Guid id,
        out ResolvedNodeInfo info)
    {
        if (lookup.TryGetValue(BuildNodeKey(type, id), out info!))
        {
            return true;
        }

        return false;
    }

    private static string BuildNodeKey(TopologyNodeType type, Guid id) => $"{type}:{id:N}";

    private static FiberRouteDto MapFiberRouteDto(
        FiberRoute r,
        Dictionary<string, ResolvedNodeInfo> lookup)
    {
        string? originName = null;
        if (r.OriginNodeType.HasValue && r.OriginNodeId.HasValue &&
            lookup.TryGetValue(BuildNodeKey(r.OriginNodeType.Value, r.OriginNodeId.Value), out var orig))
        {
            originName = orig.Name;
        }

        string? targetName = null;
        if (r.TargetNodeType.HasValue && r.TargetNodeId.HasValue &&
            lookup.TryGetValue(BuildNodeKey(r.TargetNodeType.Value, r.TargetNodeId.Value), out var tgt))
        {
            targetName = tgt.Name;
        }

        return new FiberRouteDto(
            r.Id,
            r.Name,
            r.StrandCount,
            FiberRoute.NormalizeRouteType(r.RouteType),
            JsonSerializer.Deserialize<List<double[]>>(r.CoordinatesJson) ?? [],
            r.OriginNodeType?.ToString(),
            r.OriginNodeId,
            originName,
            r.TargetNodeType?.ToString(),
            r.TargetNodeId,
            targetName,
            r.UsedStrandCount,
            r.ParentCableReference,
            r.IsLinked);
    }

    public async Task<PagedOnuDirectoryDto> ListOnusDirectoryAsync(
        string? search,
        string? stateFilter,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 5, 100);

        var onus = await repository.ListOnusAsync(ct);
        var naps = await repository.ListNapBoxesAsync(ct);

        var napBySmartOltId = naps
            .Where(n => !string.IsNullOrWhiteSpace(n.SmartOltOdbId))
            .GroupBy(n => n.SmartOltOdbId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var napByName = naps
            .GroupBy(n => n.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var items = onus.Select(o =>
        {
            NapBox? matchedNap = null;
            if (!string.IsNullOrWhiteSpace(o.SmartOltOdbId) &&
                napBySmartOltId.TryGetValue(o.SmartOltOdbId, out var byId))
            {
                matchedNap = byId;
            }
            else if (!string.IsNullOrWhiteSpace(o.OdbName) &&
                     napByName.TryGetValue(o.OdbName, out var byName))
            {
                matchedNap = byName;
            }

            var mapState = o.Status switch
            {
                OnuStatus.Los => "Los",
                OnuStatus.PowerFail => "PowerFail",
                OnuStatus.Online when o.SignalQuality is SignalQuality.Attenuated or SignalQuality.Critical => "Degraded",
                OnuStatus.Online => "Online",
                _ => "Offline"
            };

            return new OnuDirectoryItemDto(
                o.Id,
                o.UniqueExternalId,
                o.SerialNumber,
                o.CustomerName,
                o.Address,
                o.Status.ToString(),
                o.SignalQuality.ToString(),
                mapState,
                o.Signal1310Dbm,
                o.Signal1490Dbm,
                o.SmartOltOltId,
                o.OltName,
                o.Board,
                o.Port,
                o.OnuIndex,
                matchedNap?.Id,
                matchedNap?.Name ?? o.OdbName,
                matchedNap?.ZoneName,
                o.OdbPort,
                o.Latitude ?? matchedNap?.Latitude,
                o.Longitude ?? matchedNap?.Longitude,
                o.LastStatusChangeUtc);
        }).AsEnumerable();

        if (!string.IsNullOrWhiteSpace(stateFilter) &&
            !string.Equals(stateFilter, "All", StringComparison.OrdinalIgnoreCase))
        {
            items = items.Where(i => string.Equals(i.MapState, stateFilter, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            items = items.Where(i =>
                i.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                i.SerialNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                i.ExternalId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                i.OltName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (i.NapName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (i.Address?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var ordered = items
            .OrderBy(i => i.MapState switch
            {
                "Los" => 0,
                "PowerFail" => 1,
                "Degraded" => 2,
                "Offline" => 3,
                _ => 4
            })
            .ThenBy(i => i.Name)
            .ToList();

        var totalCount = ordered.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)safePageSize));
        var currentPage = Math.Min(safePage, totalPages);
        var pagedItems = ordered
            .Skip((currentPage - 1) * safePageSize)
            .Take(safePageSize)
            .ToList();

        return new PagedOnuDirectoryDto(pagedItems, totalCount, currentPage, safePageSize, totalPages);
    }

    public async Task<CableReserveDto> RegisterCableReserveAsync(RegisterCableReserveRequest request, CancellationToken ct)
    {
        var reserve = new CableReserve
        {
            TenantId = tenantContext.CurrentTenantId,
            Label = request.Label,
            LengthMeters = request.LengthMeters,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Note = request.Note,
            RecordedUtc = DateTime.UtcNow
        };

        await repository.AddCableReserveAsync(reserve, ct);

        return new CableReserveDto(
            reserve.Id,
            reserve.Label,
            reserve.LengthMeters,
            reserve.Latitude,
            reserve.Longitude,
            reserve.Note,
            reserve.RecordedUtc);
    }

    public static List<Onu> FilterOnusForNap(IReadOnlyList<Onu> onus, NapBox nap)
    {
        return onus.Where(o =>
            (!string.IsNullOrWhiteSpace(o.SmartOltOdbId) &&
             string.Equals(o.SmartOltOdbId, nap.SmartOltOdbId, StringComparison.OrdinalIgnoreCase)) ||
            (!string.IsNullOrWhiteSpace(o.OdbName) &&
             string.Equals(o.OdbName, nap.Name, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    private static string ResolveNapOperationalState(int occupied, int free, int los, int powerFail)
    {
        if (occupied >= 2 && los >= Math.Max(2, occupied / 2))
        {
            return "FiberCut";
        }

        if (occupied >= 2 && powerFail >= Math.Max(2, occupied / 2))
        {
            return "PowerOutage";
        }

        return free == 0 ? "Full" : "Available";
    }

    private static NapPortDetailDto MapOccupiedPort(int portNumber, Onu onu)
    {
        return new NapPortDetailDto(
            portNumber,
            true,
            onu.UniqueExternalId,
            onu.SerialNumber,
            onu.CustomerName,
            onu.Address,
            onu.SealNumber,
            onu.Status.ToString(),
            onu.SignalQuality.ToString(),
            onu.Signal1310Dbm,
            onu.Signal1490Dbm,
            onu.OltName,
            $"{onu.Board}/{onu.Port}:{onu.OnuIndex}",
            onu.LastStatusChangeUtc);
    }
}
