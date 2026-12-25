using Microsoft.EntityFrameworkCore;
using VisorFtth.Application.Common;
using VisorFtth.Domain.Monitoring;
using VisorFtth.Domain.OpticalNetwork;
using VisorFtth.Domain.OutsidePlant;
using VisorFtth.Domain.Tenants;
using VisorFtth.Domain.Tickets;

namespace VisorFtth.Infrastructure.Persistence;

public sealed class FtthDbContext(
    DbContextOptions<FtthDbContext> options,
    ITenantContext tenantContext) : DbContext(options)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantIntegration> TenantIntegrations => Set<TenantIntegration>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Olt> Olts => Set<Olt>();
    public DbSet<NapBox> NapBoxes => Set<NapBox>();
    public DbSet<NapInternalSplitter> NapInternalSplitters => Set<NapInternalSplitter>();
    public DbSet<DistributionCabinet> DistributionCabinets => Set<DistributionCabinet>();
    public DbSet<FiberRoute> FiberRoutes => Set<FiberRoute>();
    public DbSet<FiberStrand> FiberStrands => Set<FiberStrand>();
    public DbSet<CableReserve> CableReserves => Set<CableReserve>();
    public DbSet<FieldPhoto> FieldPhotos => Set<FieldPhoto>();
    public DbSet<Onu> Onus => Set<Onu>();
    public DbSet<OnuSignalHistory> OnuSignalHistories => Set<OnuSignalHistory>();
    public DbSet<CoverageQueryLog> CoverageQueryLogs => Set<CoverageQueryLog>();
    public DbSet<MassOutageAlert> MassOutageAlerts => Set<MassOutageAlert>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<TicketPhoto> TicketPhotos => Set<TicketPhoto>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<Olt>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<NapBox>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<NapInternalSplitter>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<DistributionCabinet>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<FiberRoute>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<FiberStrand>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<CableReserve>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<FieldPhoto>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<Onu>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<OnuSignalHistory>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<CoverageQueryLog>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<MassOutageAlert>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<SupportTicket>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);
        modelBuilder.Entity<TicketPhoto>().HasQueryFilter(e => e.TenantId == tenantContext.CurrentTenantId);

        modelBuilder.Entity<Tenant>().HasIndex(e => e.Subdomain).IsUnique();
        modelBuilder.Entity<TenantIntegration>().HasIndex(e => e.TenantId).IsUnique();
        modelBuilder.Entity<User>().HasIndex(e => e.Email).IsUnique();
        modelBuilder.Entity<User>().HasIndex(e => new { e.TenantId, e.Email }).IsUnique();
        modelBuilder.Entity<Olt>().HasIndex(e => new { e.TenantId, e.SmartOltId }).IsUnique();
        modelBuilder.Entity<NapBox>().HasIndex(e => new { e.TenantId, e.SmartOltOdbId }).IsUnique();
        modelBuilder.Entity<DistributionCabinet>().HasIndex(e => new { e.TenantId, e.SmartOltCabinetId }).IsUnique();
        modelBuilder.Entity<Onu>().HasIndex(e => new { e.TenantId, e.UniqueExternalId }).IsUnique();
        modelBuilder.Entity<Onu>().HasIndex(e => new { e.TenantId, e.SmartOltOltId, e.Board, e.Port });
        modelBuilder.Entity<OnuSignalHistory>().HasIndex(e => new { e.TenantId, e.OnuId, e.RecordedUtc });
        modelBuilder.Entity<CoverageQueryLog>().HasIndex(e => new { e.TenantId, e.HasCoverage, e.QueriedUtc });
        modelBuilder.Entity<FiberRoute>().HasIndex(e => e.TenantId);
        modelBuilder.Entity<FiberStrand>().HasIndex(e => new { e.TenantId, e.FiberRouteId, e.StrandNumber }).IsUnique();
        modelBuilder.Entity<NapInternalSplitter>().HasIndex(e => new { e.TenantId, e.NapBoxId });
        modelBuilder.Entity<FieldPhoto>().HasIndex(e => new { e.TenantId, e.NapBoxId, e.CreatedUtc });
        modelBuilder.Entity<CableReserve>().HasIndex(e => e.TenantId);
        modelBuilder.Entity<MassOutageAlert>().HasIndex(e => new { e.TenantId, e.IsActive });
        modelBuilder.Entity<MassOutageAlert>().HasIndex(e => new { e.TenantId, e.Scope, e.ReferenceId, e.IsActive });
        modelBuilder.Entity<SupportTicket>().HasIndex(e => new { e.TenantId, e.Code }).IsUnique();
        modelBuilder.Entity<SupportTicket>().HasIndex(e => new { e.TenantId, e.Status, e.CreatedUtc });
        modelBuilder.Entity<SupportTicket>().HasIndex(e => new { e.TenantId, e.AssignedToUserId });
        modelBuilder.Entity<TicketPhoto>().HasIndex(e => new { e.TenantId, e.TicketId, e.CreatedUtc });
    }
}
