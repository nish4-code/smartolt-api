using VisorFtth.Application.Common;
using VisorFtth.Domain.OutsidePlant;

namespace VisorFtth.Application.OutsidePlant;

public sealed record NapSplitterDto(
    Guid Id,
    string SplitterType,
    int OutputCount,
    string? TrunkFiberConnection,
    string? Note);

public sealed record NapTechnicalSheetDto(
    Guid NapId,
    string EnclosureType,
    string PhysicalCapacityStatus,
    int? FreePassThroughStrands,
    string? PassThroughNote,
    IReadOnlyList<NapSplitterDto> Splitters);

public sealed record UpsertNapSplitterItem(
    string SplitterType,
    int OutputCount,
    string? TrunkFiberConnection,
    string? Note);

public sealed record UpdateNapTechnicalSheetRequest(
    EnclosureType EnclosureType,
    PhysicalCapacityStatus PhysicalCapacityStatus,
    int? FreePassThroughStrands,
    string? PassThroughNote,
    IReadOnlyList<UpsertNapSplitterItem> Splitters);

public sealed record FiberStrandDto(
    Guid Id,
    int StrandNumber,
    int BufferTubeNumber,
    string ColorName,
    string Status,
    string? UsedByNote);

public sealed record FiberRouteStrandsDto(
    Guid RouteId,
    string RouteName,
    int StrandCount,
    string RouteType,
    int FreeCount,
    int OccupiedCount,
    int ReservedCount,
    int DamagedCount,
    IReadOnlyList<FiberStrandDto> Strands);

public sealed record UpdateFiberStrandItem(
    int StrandNumber,
    FiberStrandStatus Status,
    string? UsedByNote);

public sealed record UpdateFiberStrandsRequest(
    IReadOnlyList<UpdateFiberStrandItem> Strands);

public sealed record FieldPhotoDto(
    Guid Id,
    Guid NapBoxId,
    string Category,
    string FileName,
    string ContentType,
    long SizeBytes,
    string? Note,
    Guid? UploadedByUserId,
    DateTime CreatedUtc);

public sealed record PhotoUploadOutcome(
    bool Success,
    bool NotFound,
    FieldPhotoDto? Photo,
    string? ErrorMessage);

public sealed record PhotoStreamResult(
    Stream Stream,
    string ContentType,
    string FileName);

public sealed class FieldTechnicalSheetUseCases(
    IFtthRepository repository,
    ITenantContext tenantContext,
    IFieldPhotoStorage photoStorage)
{
    private const long MaxPhotoSizeBytes = 2 * 1024 * 1024;
    private const int MaxPhotosPerNap = 5;

    private static readonly Dictionary<string, string> AllowedMimeToExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp"
    };

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    };

    public async Task<NapTechnicalSheetDto?> GetNapTechnicalSheetAsync(Guid napId, CancellationToken ct)
    {
        var nap = await repository.GetNapBoxByIdAsync(napId, ct);
        if (nap is null)
        {
            return null;
        }

        var splitters = await repository.ListNapSplittersAsync(napId, ct);
        return MapTechnicalSheet(nap, splitters);
    }

    public async Task<NapTechnicalSheetDto?> UpdateNapTechnicalSheetAsync(
        Guid napId,
        UpdateNapTechnicalSheetRequest request,
        CancellationToken ct)
    {
        var nap = await repository.GetNapBoxByIdAsync(napId, ct);
        if (nap is null)
        {
            return null;
        }

        nap.UpdateTechnicalSheet(
            request.EnclosureType,
            request.PhysicalCapacityStatus,
            request.FreePassThroughStrands,
            request.PassThroughNote);

        await repository.UpdateNapBoxAsync(nap, ct);

        var tenantId = tenantContext.CurrentTenantId;
        var splitters = request.Splitters
            .Where(s => !string.IsNullOrWhiteSpace(s.SplitterType))
            .Select(s => new NapInternalSplitter
            {
                TenantId = tenantId,
                NapBoxId = napId,
                SplitterType = s.SplitterType.Trim(),
                OutputCount = Math.Clamp(s.OutputCount, 1, 64),
                TrunkFiberConnection = string.IsNullOrWhiteSpace(s.TrunkFiberConnection)
                    ? null
                    : s.TrunkFiberConnection.Trim(),
                Note = string.IsNullOrWhiteSpace(s.Note) ? null : s.Note.Trim()
            })
            .ToList();

        await repository.ReplaceNapSplittersAsync(napId, splitters, ct);
        var saved = await repository.ListNapSplittersAsync(napId, ct);
        return MapTechnicalSheet(nap, saved);
    }

    public async Task<FiberRouteStrandsDto?> GetFiberRouteStrandsAsync(Guid routeId, CancellationToken ct)
    {
        var route = await repository.GetFiberRouteByIdAsync(routeId, ct);
        if (route is null)
        {
            return null;
        }

        var strands = await EnsureStrandsExistAsync(route, ct);
        return MapRouteStrands(route, strands);
    }

    public async Task<FiberRouteStrandsDto?> UpdateFiberStrandsAsync(
        Guid routeId,
        UpdateFiberStrandsRequest request,
        CancellationToken ct)
    {
        var route = await repository.GetFiberRouteByIdAsync(routeId, ct);
        if (route is null)
        {
            return null;
        }

        var strands = await EnsureStrandsExistAsync(route, ct);
        var byNumber = strands.ToDictionary(s => s.StrandNumber);
        var modified = new List<FiberStrand>();

        foreach (var item in request.Strands)
        {
            if (!byNumber.TryGetValue(item.StrandNumber, out var strand))
            {
                continue;
            }

            strand.Status = item.Status;
            strand.UsedByNote = string.IsNullOrWhiteSpace(item.UsedByNote)
                ? null
                : item.UsedByNote.Trim();
            modified.Add(strand);
        }

        if (modified.Count > 0)
        {
            await repository.UpdateFiberStrandsAsync(modified, ct);
        }

        var refreshed = await repository.ListFiberStrandsAsync(routeId, ct);
        return MapRouteStrands(route, refreshed);
    }

    public async Task<IReadOnlyList<FieldPhotoDto>> ListNapPhotosAsync(Guid napId, CancellationToken ct)
    {
        var photos = await repository.ListNapPhotosAsync(napId, ct);
        return photos.Select(MapPhoto).ToList();
    }

    public async Task<PhotoUploadOutcome> UploadNapPhotoAsync(
        Guid napId,
        FieldPhotoCategory category,
        string? note,
        string originalFileName,
        string contentType,
        long length,
        Stream content,
        Guid? uploadedByUserId,
        CancellationToken ct)
    {
        var nap = await repository.GetNapBoxByIdAsync(napId, ct);
        if (nap is null)
        {
            return new PhotoUploadOutcome(false, true, null, "Caja NAP no encontrada.");
        }

        if (length <= 0)
        {
            return new PhotoUploadOutcome(false, false, null, "El archivo está vacío.");
        }

        if (length > MaxPhotoSizeBytes)
        {
            return new PhotoUploadOutcome(
                false,
                false,
                null,
                "La imagen supera el tamaño máximo permitido de 2 MB.");
        }

        if (!AllowedMimeToExtension.TryGetValue(contentType, out var safeExtension))
        {
            return new PhotoUploadOutcome(
                false,
                false,
                null,
                "Formato no permitido. Usa únicamente imágenes JPEG, PNG o WebP.");
        }

        var originalExt = Path.GetExtension(originalFileName);
        if (!string.IsNullOrWhiteSpace(originalExt) && !AllowedExtensions.Contains(originalExt))
        {
            return new PhotoUploadOutcome(
                false,
                false,
                null,
                "Extensión de archivo no permitida. Usa .jpg, .png o .webp.");
        }

        var existingCount = await repository.CountNapPhotosAsync(napId, ct);
        if (existingCount >= MaxPhotosPerNap)
        {
            return new PhotoUploadOutcome(
                false,
                false,
                null,
                $"Esta caja ya alcanzó el límite de {MaxPhotosPerNap} fotos. Elimina una para subir otra.");
        }

        var tenantId = tenantContext.CurrentTenantId;
        var stored = await photoStorage.SaveAsync(tenantId, napId, content, safeExtension, ct);

        var entity = new FieldPhoto
        {
            TenantId = tenantId,
            NapBoxId = napId,
            Category = category,
            FileName = stored.FileName,
            RelativePath = stored.RelativePath,
            ContentType = contentType,
            SizeBytes = stored.SizeBytes,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            UploadedByUserId = uploadedByUserId,
            CreatedUtc = DateTime.UtcNow
        };

        await repository.AddFieldPhotoAsync(entity, ct);
        return new PhotoUploadOutcome(true, false, MapPhoto(entity), null);
    }

    public async Task<PhotoStreamResult?> OpenPhotoStreamAsync(Guid photoId, CancellationToken ct)
    {
        var photo = await repository.GetFieldPhotoByIdAsync(photoId, ct);
        if (photo is null)
        {
            return null;
        }

        var stream = photoStorage.OpenRead(photo.RelativePath);
        if (stream is null)
        {
            return null;
        }

        return new PhotoStreamResult(stream, photo.ContentType, photo.FileName);
    }

    public async Task<bool> DeletePhotoAsync(Guid photoId, CancellationToken ct)
    {
        var photo = await repository.GetFieldPhotoByIdAsync(photoId, ct);
        if (photo is null)
        {
            return false;
        }

        photoStorage.DeleteIfExists(photo.RelativePath);
        await repository.DeleteFieldPhotoAsync(photo, ct);
        return true;
    }

    private async Task<IReadOnlyList<FiberStrand>> EnsureStrandsExistAsync(
        FiberRoute route,
        CancellationToken ct)
    {
        var existing = await repository.ListFiberStrandsAsync(route.Id, ct);
        if (existing.Count > 0)
        {
            return existing;
        }

        var generated = FiberStrand.GenerateStandardStrands(
            tenantContext.CurrentTenantId,
            route.Id,
            route.StrandCount);

        await repository.AddFiberStrandsAsync(generated, ct);
        return await repository.ListFiberStrandsAsync(route.Id, ct);
    }

    private static NapTechnicalSheetDto MapTechnicalSheet(
        NapBox nap,
        IReadOnlyList<NapInternalSplitter> splitters)
    {
        return new NapTechnicalSheetDto(
            nap.Id,
            nap.EnclosureType.ToString(),
            nap.PhysicalCapacityStatus.ToString(),
            nap.FreePassThroughStrands,
            nap.PassThroughNote,
            splitters.Select(s => new NapSplitterDto(
                s.Id,
                s.SplitterType,
                s.OutputCount,
                s.TrunkFiberConnection,
                s.Note)).ToList());
    }

    private static FiberRouteStrandsDto MapRouteStrands(
        FiberRoute route,
        IReadOnlyList<FiberStrand> strands)
    {
        var ordered = strands.OrderBy(s => s.StrandNumber).ToList();
        return new FiberRouteStrandsDto(
            route.Id,
            route.Name,
            route.StrandCount,
            route.RouteType,
            ordered.Count(s => s.Status == FiberStrandStatus.Libre),
            ordered.Count(s => s.Status == FiberStrandStatus.Ocupado),
            ordered.Count(s => s.Status == FiberStrandStatus.Reservado),
            ordered.Count(s => s.Status == FiberStrandStatus.Danado),
            ordered.Select(s => new FiberStrandDto(
                s.Id,
                s.StrandNumber,
                s.BufferTubeNumber,
                s.ColorName,
                s.Status.ToString(),
                s.UsedByNote)).ToList());
    }

    private static FieldPhotoDto MapPhoto(FieldPhoto photo) =>
        new(
            photo.Id,
            photo.NapBoxId,
            photo.Category.ToString(),
            photo.FileName,
            photo.ContentType,
            photo.SizeBytes,
            photo.Note,
            photo.UploadedByUserId,
            photo.CreatedUtc);
}
