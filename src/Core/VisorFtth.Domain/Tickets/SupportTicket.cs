using VisorFtth.Domain.Common;

namespace VisorFtth.Domain.Tickets;

public enum TicketCategory
{
    Averia = 1,
    Instalacion = 2,
    Revision = 3
}

public enum TicketPriority
{
    Baja = 1,
    Media = 2,
    Alta = 3,
    Critica = 4
}

public enum TicketStatus
{
    Abierto = 1,
    EnProceso = 2,
    Resuelto = 3
}

public enum TicketPhotoStage
{
    Referencia = 1,
    Evidencia = 2
}

public sealed class SupportTicket : TenantEntity
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TicketCategory Category { get; set; } = TicketCategory.Averia;
    public TicketPriority Priority { get; set; } = TicketPriority.Media;
    public TicketStatus Status { get; set; } = TicketStatus.Abierto;
    public Guid? NapBoxId { get; set; }
    public Guid? OnuId { get; set; }
    public Guid? AlertId { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? Address { get; set; }
    public DateTime? ScheduledVisitUtc { get; set; }
    public string? ReferenceLabel { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public Guid? AssignedToUserId { get; set; }
    public string? ResolutionNote { get; set; }
    public string? WorkOutcome { get; set; }
    public double? FinalRxSignalDbm { get; set; }
    public string? MaterialsUsedJson { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedUtc { get; set; }

    public void Resolve(
        string resolutionNote,
        string? workOutcome = null,
        string? materialsUsedJson = null,
        double? finalRxSignalDbm = null)
    {
        if (string.IsNullOrWhiteSpace(resolutionNote))
        {
            throw new ArgumentException("Debes indicar una nota de resolución para cerrar el ticket.", nameof(resolutionNote));
        }

        Status = TicketStatus.Resuelto;
        ResolutionNote = resolutionNote.Trim();
        WorkOutcome = string.IsNullOrWhiteSpace(workOutcome) ? null : workOutcome.Trim();
        MaterialsUsedJson = string.IsNullOrWhiteSpace(materialsUsedJson) ? null : materialsUsedJson;
        FinalRxSignalDbm = finalRxSignalDbm;
        ResolvedUtc = DateTime.UtcNow;
    }
}

public sealed class TicketPhoto : TenantEntity
{
    public Guid TicketId { get; set; }
    public TicketPhotoStage Stage { get; set; } = TicketPhotoStage.Evidencia;
    public string FileName { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string? Note { get; set; }
    public Guid? UploadedByUserId { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
