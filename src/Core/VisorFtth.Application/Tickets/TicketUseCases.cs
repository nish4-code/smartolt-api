using System.Text.Json;
using VisorFtth.Application.Common;
using VisorFtth.Domain.Tickets;

namespace VisorFtth.Application.Tickets;

public sealed record TicketMaterialItemDto(
    string Name,
    decimal Quantity,
    string Unit);

public sealed record SupportTicketDto(
    Guid Id,
    string Code,
    string Title,
    string? Description,
    string Category,
    string Priority,
    string Status,
    Guid? NapBoxId,
    Guid? OnuId,
    Guid? AlertId,
    string? CustomerName,
    string? CustomerPhone,
    string? Address,
    DateTime? ScheduledVisitUtc,
    string? ReferenceLabel,
    double? Latitude,
    double? Longitude,
    Guid? AssignedToUserId,
    string? AssignedToName,
    string? ResolutionNote,
    string? WorkOutcome,
    double? FinalRxSignalDbm,
    IReadOnlyList<TicketMaterialItemDto> MaterialsUsed,
    int PhotoCount,
    DateTime CreatedUtc,
    DateTime? ResolvedUtc);

public sealed record TicketAssigneeDto(
    Guid UserId,
    string FullName,
    string Role);

public sealed record TicketPhotoDto(
    Guid Id,
    Guid TicketId,
    string Stage,
    string FileName,
    string ContentType,
    long SizeBytes,
    string? Note,
    Guid? UploadedByUserId,
    DateTime CreatedUtc);

public sealed record UploadTicketPhotoOutcome(
    bool Success,
    bool NotFound,
    TicketPhotoDto? Photo,
    string? ErrorMessage);

public sealed record TicketPhotoStreamResult(
    Stream Stream,
    string ContentType,
    string FileName);

public sealed record CreateTicketRequest(
    string Title,
    string? Description,
    TicketCategory Category,
    TicketPriority Priority,
    Guid? NapBoxId,
    Guid? OnuId,
    Guid? AlertId,
    string? CustomerName,
    string? CustomerPhone,
    string? Address,
    DateTime? ScheduledVisitUtc,
    string? ReferenceLabel,
    double? Latitude,
    double? Longitude,
    Guid? AssignedToUserId);

public sealed record UpdateTicketRequest(
    TicketStatus? Status,
    TicketPriority? Priority,
    Guid? AssignedToUserId,
    bool ClearAssignee = false);

public sealed record ResolveTicketRequest(
    string ResolutionNote,
    string? WorkOutcome = null,
    IReadOnlyList<TicketMaterialItemDto>? MaterialsUsed = null,
    double? FinalRxSignalDbm = null);

public sealed class TicketUseCases(
    IFtthRepository repository,
    ITenantContext tenantContext,
    IFieldPhotoStorage photoStorage)
{
    private const long MaxPhotoSizeBytes = 2 * 1024 * 1024;
    private const int MaxPhotosPerTicket = 5;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly Dictionary<string, string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/jpg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp"
    };

    public async Task<IReadOnlyList<SupportTicketDto>> ListTicketsAsync(
        TicketStatus? status,
        Guid? assignedToUserId,
        string? search,
        CancellationToken ct)
    {
        var tickets = await repository.ListTicketsAsync(status, assignedToUserId, search, ct);
        var users = await repository.ListTenantUsersAsync(ct);
        var userNames = users.ToDictionary(u => u.Id, u => u.FullName);
        var photoCounts = await repository.CountPhotosByTicketIdsAsync(
            tickets.Select(t => t.Id).ToList(),
            ct);

        return tickets.Select(t => Map(t, userNames, photoCounts.GetValueOrDefault(t.Id))).ToList();
    }

    public async Task<IReadOnlyList<TicketAssigneeDto>> ListAssigneesAsync(CancellationToken ct)
    {
        var users = await repository.ListTenantUsersAsync(ct);
        return users
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName)
            .Select(u => new TicketAssigneeDto(u.Id, u.FullName, u.Role.ToString()))
            .ToList();
    }

    public async Task<SupportTicketDto> CreateTicketAsync(
        CreateTicketRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ArgumentException("El título del ticket es obligatorio.", nameof(request));
        }

        var lat = request.Latitude;
        var lng = request.Longitude;
        var referenceLabel = string.IsNullOrWhiteSpace(request.ReferenceLabel)
            ? null
            : request.ReferenceLabel.Trim();

        if ((!lat.HasValue || !lng.HasValue) && request.NapBoxId.HasValue)
        {
            var nap = await repository.GetNapBoxByIdAsync(request.NapBoxId.Value, ct);
            if (nap is not null)
            {
                lat ??= nap.Latitude;
                lng ??= nap.Longitude;
                referenceLabel ??= nap.Name;
            }
        }

        if ((!lat.HasValue || !lng.HasValue) && request.OnuId.HasValue)
        {
            var onu = await repository.GetOnuByIdAsync(request.OnuId.Value, ct);
            if (onu is not null)
            {
                lat ??= onu.Latitude;
                lng ??= onu.Longitude;
                referenceLabel ??= onu.CustomerName;
            }
        }

        Guid? validAssigneeId = null;
        if (request.AssignedToUserId.HasValue)
        {
            var assignee = await repository.GetUserByIdAsync(request.AssignedToUserId.Value, ct);
            if (assignee is not null && assignee.IsActive)
            {
                validAssigneeId = assignee.Id;
            }
        }

        var existingCount = await repository.CountTenantTicketsAsync(ct);
        var code = $"TK-{existingCount + 1:D4}";

        var ticket = new SupportTicket
        {
            TenantId = tenantContext.CurrentTenantId,
            Code = code,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Category = request.Category,
            Priority = request.Priority,
            Status = TicketStatus.Abierto,
            NapBoxId = request.NapBoxId,
            OnuId = request.OnuId,
            AlertId = request.AlertId,
            CustomerName = string.IsNullOrWhiteSpace(request.CustomerName) ? null : request.CustomerName.Trim(),
            CustomerPhone = string.IsNullOrWhiteSpace(request.CustomerPhone) ? null : request.CustomerPhone.Trim(),
            Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim(),
            ScheduledVisitUtc = request.ScheduledVisitUtc,
            ReferenceLabel = referenceLabel,
            Latitude = lat,
            Longitude = lng,
            AssignedToUserId = validAssigneeId,
            CreatedUtc = DateTime.UtcNow
        };

        await repository.AddTicketAsync(ticket, ct);

        var users = await repository.ListTenantUsersAsync(ct);
        var userNames = users.ToDictionary(u => u.Id, u => u.FullName);
        return Map(ticket, userNames, 0);
    }

    public async Task<SupportTicketDto?> UpdateTicketAsync(
        Guid ticketId,
        UpdateTicketRequest request,
        CancellationToken ct)
    {
        var ticket = await repository.GetTicketByIdAsync(ticketId, ct);
        if (ticket is null)
        {
            return null;
        }

        if (request.Status.HasValue)
        {
            ticket.Status = request.Status.Value;
            if (request.Status.Value != TicketStatus.Resuelto)
            {
                ticket.ResolvedUtc = null;
            }
            else if (!ticket.ResolvedUtc.HasValue)
            {
                ticket.ResolvedUtc = DateTime.UtcNow;
            }
        }

        if (request.Priority.HasValue)
        {
            ticket.Priority = request.Priority.Value;
        }

        if (request.ClearAssignee)
        {
            ticket.AssignedToUserId = null;
        }
        else if (request.AssignedToUserId.HasValue)
        {
            var assignee = await repository.GetUserByIdAsync(request.AssignedToUserId.Value, ct);
            if (assignee is not null && assignee.IsActive)
            {
                ticket.AssignedToUserId = assignee.Id;
            }
        }

        await repository.UpdateTicketAsync(ticket, ct);

        var users = await repository.ListTenantUsersAsync(ct);
        var userNames = users.ToDictionary(u => u.Id, u => u.FullName);
        var photoCount = await repository.CountTicketPhotosAsync(ticket.Id, ct);
        return Map(ticket, userNames, photoCount);
    }

    public async Task<SupportTicketDto?> ResolveTicketAsync(
        Guid ticketId,
        ResolveTicketRequest request,
        CancellationToken ct)
    {
        var ticket = await repository.GetTicketByIdAsync(ticketId, ct);
        if (ticket is null)
        {
            return null;
        }

        var cleanMaterials = (request.MaterialsUsed ?? [])
            .Where(m => !string.IsNullOrWhiteSpace(m.Name) && m.Quantity > 0)
            .Select(m => new TicketMaterialItemDto(
                m.Name.Trim(),
                m.Quantity,
                string.IsNullOrWhiteSpace(m.Unit) ? "und" : m.Unit.Trim()))
            .ToList();

        var serializedMaterials = cleanMaterials.Count > 0
            ? JsonSerializer.Serialize(cleanMaterials, JsonOptions)
            : null;

        ticket.Resolve(
            request.ResolutionNote,
            request.WorkOutcome,
            serializedMaterials,
            request.FinalRxSignalDbm);
        await repository.UpdateTicketAsync(ticket, ct);

        var users = await repository.ListTenantUsersAsync(ct);
        var userNames = users.ToDictionary(u => u.Id, u => u.FullName);
        var photoCount = await repository.CountTicketPhotosAsync(ticket.Id, ct);
        return Map(ticket, userNames, photoCount);
    }

    public async Task<IReadOnlyList<TicketPhotoDto>> ListTicketPhotosAsync(
        Guid ticketId,
        CancellationToken ct)
    {
        var photos = await repository.ListTicketPhotosAsync(ticketId, ct);
        return photos.Select(MapPhoto).ToList();
    }

    public async Task<UploadTicketPhotoOutcome> UploadTicketPhotoAsync(
        Guid ticketId,
        TicketPhotoStage stage,
        string? note,
        string originalFileName,
        string contentType,
        long contentLength,
        Stream contentStream,
        Guid? uploadedByUserId,
        CancellationToken ct)
    {
        var ticket = await repository.GetTicketByIdAsync(ticketId, ct);
        if (ticket is null)
        {
            return new UploadTicketPhotoOutcome(false, true, null, "Ticket no encontrado.");
        }

        if (contentLength <= 0 || contentLength > MaxPhotoSizeBytes)
        {
            return new UploadTicketPhotoOutcome(
                false,
                false,
                null,
                "La imagen debe pesar máximo 2 MB.");
        }

        if (!AllowedMimeTypes.TryGetValue(contentType, out var expectedExtension))
        {
            return new UploadTicketPhotoOutcome(
                false,
                false,
                null,
                "Formato no permitido. Solo se aceptan imágenes JPEG, PNG o WebP.");
        }

        var currentCount = await repository.CountTicketPhotosAsync(ticketId, ct);
        if (currentCount >= MaxPhotosPerTicket)
        {
            return new UploadTicketPhotoOutcome(
                false,
                false,
                null,
                $"Se alcanzó el límite de {MaxPhotosPerTicket} fotos por ticket.");
        }

        var ext = Path.GetExtension(originalFileName);
        var safeExt = string.IsNullOrWhiteSpace(ext) ? expectedExtension : ext.ToLowerInvariant();
        if (safeExt is not (".jpg" or ".jpeg" or ".png" or ".webp"))
        {
            safeExt = expectedExtension;
        }

        var stored = await photoStorage.SaveTicketPhotoAsync(
            tenantContext.CurrentTenantId,
            ticketId,
            contentStream,
            safeExt,
            ct);

        var entity = new TicketPhoto
        {
            TenantId = tenantContext.CurrentTenantId,
            TicketId = ticketId,
            Stage = stage,
            FileName = stored.FileName,
            RelativePath = stored.RelativePath,
            ContentType = contentType,
            SizeBytes = stored.SizeBytes,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            UploadedByUserId = uploadedByUserId,
            CreatedUtc = DateTime.UtcNow
        };

        await repository.AddTicketPhotoAsync(entity, ct);
        return new UploadTicketPhotoOutcome(true, false, MapPhoto(entity), null);
    }

    public async Task<TicketPhotoStreamResult?> OpenTicketPhotoStreamAsync(
        Guid photoId,
        CancellationToken ct)
    {
        var photo = await repository.GetTicketPhotoByIdAsync(photoId, ct);
        if (photo is null)
        {
            return null;
        }

        var stream = photoStorage.OpenRead(photo.RelativePath);
        if (stream is null)
        {
            return null;
        }

        return new TicketPhotoStreamResult(stream, photo.ContentType, photo.FileName);
    }

    public async Task<bool> DeleteTicketPhotoAsync(Guid photoId, CancellationToken ct)
    {
        var photo = await repository.GetTicketPhotoByIdAsync(photoId, ct);
        if (photo is null)
        {
            return false;
        }

        photoStorage.DeleteIfExists(photo.RelativePath);
        await repository.DeleteTicketPhotoAsync(photo, ct);
        return true;
    }

    private static SupportTicketDto Map(
        SupportTicket ticket,
        IReadOnlyDictionary<Guid, string> userNames,
        int photoCount)
    {
        string? assignedName = null;
        if (ticket.AssignedToUserId.HasValue &&
            userNames.TryGetValue(ticket.AssignedToUserId.Value, out var name))
        {
            assignedName = name;
        }

        IReadOnlyList<TicketMaterialItemDto> materials = [];
        if (!string.IsNullOrWhiteSpace(ticket.MaterialsUsedJson))
        {
            try
            {
                materials = JsonSerializer.Deserialize<List<TicketMaterialItemDto>>(
                    ticket.MaterialsUsedJson,
                    JsonOptions) ?? [];
            }
            catch
            {
                materials = [];
            }
        }

        return new SupportTicketDto(
            ticket.Id,
            ticket.Code,
            ticket.Title,
            ticket.Description,
            ticket.Category.ToString(),
            ticket.Priority.ToString(),
            ticket.Status.ToString(),
            ticket.NapBoxId,
            ticket.OnuId,
            ticket.AlertId,
            ticket.CustomerName,
            ticket.CustomerPhone,
            ticket.Address,
            ticket.ScheduledVisitUtc,
            ticket.ReferenceLabel,
            ticket.Latitude,
            ticket.Longitude,
            ticket.AssignedToUserId,
            assignedName,
            ticket.ResolutionNote,
            ticket.WorkOutcome,
            ticket.FinalRxSignalDbm,
            materials,
            photoCount,
            ticket.CreatedUtc,
            ticket.ResolvedUtc);
    }

    private static TicketPhotoDto MapPhoto(TicketPhoto photo) =>
        new(
            photo.Id,
            photo.TicketId,
            photo.Stage.ToString(),
            photo.FileName,
            photo.ContentType,
            photo.SizeBytes,
            photo.Note,
            photo.UploadedByUserId,
            photo.CreatedUtc);
}
