using Microsoft.EntityFrameworkCore;
using VisorFtth.Application.Common;
using VisorFtth.Domain.Monitoring;
using VisorFtth.Domain.OpticalNetwork;
using VisorFtth.Domain.OutsidePlant;
using VisorFtth.Domain.Tenants;
using VisorFtth.Domain.Tickets;

namespace VisorFtth.Infrastructure.Persistence;

public sealed class EfFtthRepository(FtthDbContext dbContext) : IFtthRepository
{
    public Task<Tenant?> GetTenantAsync(Guid tenantId, CancellationToken ct) =>
        dbContext.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct);

    public Task<TenantIntegration?> GetTenantIntegrationAsync(Guid tenantId, CancellationToken ct) =>
        dbContext.TenantIntegrations.FirstOrDefaultAsync(i => i.TenantId == tenantId, ct);

    public async Task<IReadOnlyList<Tenant>> ListActiveTenantsAsync(CancellationToken ct) =>
        await dbContext.Tenants.Where(t => t.IsActive).ToListAsync(ct);

    public Task<User?> GetUserByEmailAcrossTenantsAsync(string normalizedEmail, CancellationToken ct) =>
        dbContext.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

    public Task<User?> GetUserByIdAsync(Guid userId, CancellationToken ct) =>
        dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

    public async Task<IReadOnlyList<User>> ListTenantUsersAsync(CancellationToken ct) =>
        await dbContext.Users.AsNoTracking().ToListAsync(ct);

    public async Task AddUserAsync(User user, CancellationToken ct)
    {
        await dbContext.Users.AddAsync(user, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task UpdateUserAsync(User user, CancellationToken ct)
    {
        dbContext.Users.Update(user);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<SupportTicket>> ListTicketsAsync(
        TicketStatus? status,
        Guid? assignedToUserId,
        string? search,
        CancellationToken ct)
    {
        var query = dbContext.SupportTickets.AsNoTracking().AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        if (assignedToUserId.HasValue)
        {
            query = query.Where(t => t.AssignedToUserId == assignedToUserId.Value);
        }

        var list = await query
            .OrderByDescending(t => t.CreatedUtc)
            .ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            list = list
                .Where(t =>
                    t.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    t.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (t.ReferenceLabel?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (t.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        return list;
    }

    public Task<SupportTicket?> GetTicketByIdAsync(Guid ticketId, CancellationToken ct) =>
        dbContext.SupportTickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);

    public Task<int> CountTenantTicketsAsync(CancellationToken ct) =>
        dbContext.SupportTickets.CountAsync(ct);

    public async Task AddTicketAsync(SupportTicket ticket, CancellationToken ct)
    {
        await dbContext.SupportTickets.AddAsync(ticket, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task UpdateTicketAsync(SupportTicket ticket, CancellationToken ct)
    {
        dbContext.SupportTickets.Update(ticket);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<TicketPhoto>> ListTicketPhotosAsync(Guid ticketId, CancellationToken ct) =>
        await dbContext.TicketPhotos.AsNoTracking()
            .Where(p => p.TicketId == ticketId)
            .OrderByDescending(p => p.CreatedUtc)
            .ToListAsync(ct);

    public async Task<Dictionary<Guid, int>> CountPhotosByTicketIdsAsync(
        IReadOnlyList<Guid> ticketIds,
        CancellationToken ct)
    {
        if (ticketIds.Count == 0)
        {
            return new Dictionary<Guid, int>();
        }

        return await dbContext.TicketPhotos.AsNoTracking()
            .Where(p => ticketIds.Contains(p.TicketId))
            .GroupBy(p => p.TicketId)
            .Select(g => new { TicketId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TicketId, x => x.Count, ct);
    }

    public Task<int> CountTicketPhotosAsync(Guid ticketId, CancellationToken ct) =>
        dbContext.TicketPhotos.CountAsync(p => p.TicketId == ticketId, ct);

    public Task<TicketPhoto?> GetTicketPhotoByIdAsync(Guid photoId, CancellationToken ct) =>
        dbContext.TicketPhotos.FirstOrDefaultAsync(p => p.Id == photoId, ct);

    public async Task AddTicketPhotoAsync(TicketPhoto photo, CancellationToken ct)
    {
        await dbContext.TicketPhotos.AddAsync(photo, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task DeleteTicketPhotoAsync(TicketPhoto photo, CancellationToken ct)
    {
        dbContext.TicketPhotos.Remove(photo);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task UpdateTenantAsync(Tenant tenant, CancellationToken ct)
    {
        dbContext.Tenants.Update(tenant);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task SaveTenantIntegrationAsync(TenantIntegration integration, CancellationToken ct)
    {
        var exists = await dbContext.TenantIntegrations.AnyAsync(i => i.Id == integration.Id, ct);
        if (exists)
        {
            dbContext.TenantIntegrations.Update(integration);
        }
        else
        {
            await dbContext.TenantIntegrations.AddAsync(integration, ct);
        }

        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Olt>> ListOltsAsync(CancellationToken ct) =>
        await dbContext.Olts.AsNoTracking().ToListAsync(ct);

    public Task<Olt?> GetOltByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.Olts.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<IReadOnlyList<NapBox>> ListNapBoxesAsync(CancellationToken ct) =>
        await dbContext.NapBoxes.AsNoTracking().OrderBy(n => n.Name).ToListAsync(ct);

    public Task<NapBox?> GetNapBoxByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.NapBoxes.FirstOrDefaultAsync(n => n.Id == id, ct);

    public async Task<IReadOnlyList<DistributionCabinet>> ListCabinetsAsync(CancellationToken ct) =>
        await dbContext.DistributionCabinets.AsNoTracking().OrderBy(g => g.Name).ToListAsync(ct);

    public Task<DistributionCabinet?> GetCabinetByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.DistributionCabinets.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<FiberRoute>> ListFiberRoutesAsync(CancellationToken ct) =>
        await dbContext.FiberRoutes.AsNoTracking().OrderBy(r => r.Name).ToListAsync(ct);

    public Task<FiberRoute?> GetFiberRouteByIdAsync(Guid routeId, CancellationToken ct) =>
        dbContext.FiberRoutes.FirstOrDefaultAsync(r => r.Id == routeId, ct);

    public async Task<IReadOnlyList<FiberStrand>> ListFiberStrandsAsync(Guid fiberRouteId, CancellationToken ct) =>
        await dbContext.FiberStrands.AsNoTracking()
            .Where(s => s.FiberRouteId == fiberRouteId)
            .OrderBy(s => s.StrandNumber)
            .ToListAsync(ct);

    public async Task AddFiberStrandsAsync(IReadOnlyList<FiberStrand> strands, CancellationToken ct)
    {
        if (strands.Count == 0)
        {
            return;
        }

        await dbContext.FiberStrands.AddRangeAsync(strands, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task UpdateFiberStrandsAsync(IReadOnlyList<FiberStrand> strands, CancellationToken ct)
    {
        if (strands.Count == 0)
        {
            return;
        }

        var updatesById = strands.ToDictionary(s => s.Id);
        var ids = updatesById.Keys.ToList();
        var tracked = await dbContext.FiberStrands.Where(s => ids.Contains(s.Id)).ToListAsync(ct);

        foreach (var entity in tracked)
        {
            var incoming = updatesById[entity.Id];
            entity.Status = incoming.Status;
            entity.UsedByNote = incoming.UsedByNote;
        }

        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<NapInternalSplitter>> ListNapSplittersAsync(Guid napBoxId, CancellationToken ct) =>
        await dbContext.NapInternalSplitters.AsNoTracking()
            .Where(s => s.NapBoxId == napBoxId)
            .ToListAsync(ct);

    public async Task ReplaceNapSplittersAsync(
        Guid napBoxId,
        IReadOnlyList<NapInternalSplitter> splitters,
        CancellationToken ct)
    {
        var existing = await dbContext.NapInternalSplitters
            .Where(s => s.NapBoxId == napBoxId)
            .ToListAsync(ct);

        if (existing.Count > 0)
        {
            dbContext.NapInternalSplitters.RemoveRange(existing);
        }

        if (splitters.Count > 0)
        {
            await dbContext.NapInternalSplitters.AddRangeAsync(splitters, ct);
        }

        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<FieldPhoto>> ListNapPhotosAsync(Guid napBoxId, CancellationToken ct) =>
        await dbContext.FieldPhotos.AsNoTracking()
            .Where(p => p.NapBoxId == napBoxId)
            .OrderByDescending(p => p.CreatedUtc)
            .ToListAsync(ct);

    public Task<int> CountNapPhotosAsync(Guid napBoxId, CancellationToken ct) =>
        dbContext.FieldPhotos.CountAsync(p => p.NapBoxId == napBoxId, ct);

    public Task<FieldPhoto?> GetFieldPhotoByIdAsync(Guid photoId, CancellationToken ct) =>
        dbContext.FieldPhotos.FirstOrDefaultAsync(p => p.Id == photoId, ct);

    public async Task AddFieldPhotoAsync(FieldPhoto photo, CancellationToken ct)
    {
        await dbContext.FieldPhotos.AddAsync(photo, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task DeleteFieldPhotoAsync(FieldPhoto photo, CancellationToken ct)
    {
        dbContext.FieldPhotos.Remove(photo);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<CableReserve>> ListCableReservesAsync(CancellationToken ct) =>
        await dbContext.CableReserves.AsNoTracking().OrderByDescending(r => r.RecordedUtc).ToListAsync(ct);

    public async Task<IReadOnlyList<Onu>> ListOnusAsync(CancellationToken ct) =>
        await dbContext.Onus.AsNoTracking().ToListAsync(ct);

    public Task<Onu?> GetOnuByIdAsync(Guid onuId, CancellationToken ct) =>
        dbContext.Onus.AsNoTracking().FirstOrDefaultAsync(o => o.Id == onuId, ct);

    public Task<Onu?> GetOnuByExternalIdAsync(string externalId, CancellationToken ct) =>
        dbContext.Onus.FirstOrDefaultAsync(o => o.UniqueExternalId == externalId, ct);

    public async Task<IReadOnlyList<MassOutageAlert>> ListActiveAlertsAsync(CancellationToken ct) =>
        await dbContext.MassOutageAlerts.AsNoTracking()
            .Where(a => a.IsActive)
            .OrderByDescending(a => a.DetectedUtc)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<MassOutageAlert>> ListAlertsAsync(bool includeResolved, CancellationToken ct)
    {
        var query = dbContext.MassOutageAlerts.AsNoTracking();
        if (!includeResolved)
        {
            query = query.Where(a => a.IsActive);
        }

        return await query
            .OrderByDescending(a => a.IsActive)
            .ThenByDescending(a => a.DetectedUtc)
            .Take(250)
            .ToListAsync(ct);
    }

    public async Task AddCoverageQueryLogAsync(CoverageQueryLog log, CancellationToken ct)
    {
        await dbContext.CoverageQueryLogs.AddAsync(log, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<CoverageQueryLog>> ListUncoveredQueriesAsync(int limit, CancellationToken ct) =>
        await dbContext.CoverageQueryLogs.AsNoTracking()
            .Where(l => !l.HasCoverage)
            .OrderByDescending(l => l.QueriedUtc)
            .Take(limit)
            .ToListAsync(ct);

    public async Task<Dictionary<Guid, OnuSignalHistory>> GetLatestOnuSignalHistoriesAsync(
        IReadOnlyList<Guid> onuIds,
        CancellationToken ct)
    {
        if (onuIds.Count == 0)
        {
            return new Dictionary<Guid, OnuSignalHistory>();
        }

        var idSet = onuIds.ToHashSet();
        var recent = await dbContext.OnuSignalHistories.AsNoTracking()
            .Where(h => idSet.Contains(h.OnuId))
            .OrderByDescending(h => h.RecordedUtc)
            .ToListAsync(ct);

        var latest = new Dictionary<Guid, OnuSignalHistory>();
        foreach (var item in recent)
        {
            latest.TryAdd(item.OnuId, item);
        }

        return latest;
    }

    public async Task RecordOnuSignalHistoriesAsync(IReadOnlyList<OnuSignalHistory> samples, CancellationToken ct)
    {
        if (samples.Count == 0)
        {
            return;
        }

        await dbContext.OnuSignalHistories.AddRangeAsync(samples, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<OnuSignalHistory>> ListOnuSignalHistoryAsync(
        Guid onuId,
        int days,
        CancellationToken ct)
    {
        var cutoff = DateTime.UtcNow.AddDays(-days);
        return await dbContext.OnuSignalHistories.AsNoTracking()
            .Where(h => h.OnuId == onuId && h.RecordedUtc >= cutoff)
            .OrderBy(h => h.RecordedUtc)
            .ToListAsync(ct);
    }

    public async Task SaveSyncSnapshotAsync(
        IReadOnlyList<Olt> olts,
        IReadOnlyList<NapBox> napBoxes,
        IReadOnlyList<DistributionCabinet> cabinets,
        IReadOnlyList<Onu> onus,
        CancellationToken ct)
    {
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(ct)
            : null;

        await UpsertOltsAsync(olts, ct);
        await UpsertNapBoxesAsync(napBoxes, ct);
        await UpsertCabinetsAsync(cabinets, ct);
        await UpsertOnusAsync(onus, ct);

        await dbContext.SaveChangesAsync(ct);

        if (transaction is not null)
        {
            await transaction.CommitAsync(ct);
        }
    }

    public async Task AddNapBoxAsync(NapBox napBox, CancellationToken ct)
    {
        await dbContext.NapBoxes.AddAsync(napBox, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task UpdateNapBoxAsync(NapBox napBox, CancellationToken ct)
    {
        dbContext.NapBoxes.Update(napBox);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task DeleteNapBoxAsync(NapBox napBox, CancellationToken ct)
    {
        dbContext.NapBoxes.Remove(napBox);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task UpdateOnuAsync(Onu onu, CancellationToken ct)
    {
        dbContext.Onus.Update(onu);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task UpdateOnusAsync(IReadOnlyList<Onu> onus, CancellationToken ct)
    {
        if (onus.Count == 0)
        {
            return;
        }

        var updatesById = onus.ToDictionary(o => o.Id);
        var ids = updatesById.Keys.ToList();
        var tracked = await dbContext.Onus.Where(o => ids.Contains(o.Id)).ToListAsync(ct);

        foreach (var entity in tracked)
        {
            var incoming = updatesById[entity.Id];
            entity.Status = incoming.Status;
            entity.SignalQuality = incoming.SignalQuality;
            entity.Signal1310Dbm = incoming.Signal1310Dbm;
            entity.Signal1490Dbm = incoming.Signal1490Dbm;
            entity.LastStatusChangeUtc = incoming.LastStatusChangeUtc;
        }

        await dbContext.SaveChangesAsync(ct);
    }

    public async Task AddFiberRouteAsync(FiberRoute route, CancellationToken ct)
    {
        await dbContext.FiberRoutes.AddAsync(route, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task UpdateFiberRouteAsync(FiberRoute route, CancellationToken ct)
    {
        dbContext.FiberRoutes.Update(route);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task AddCableReserveAsync(CableReserve reserve, CancellationToken ct)
    {
        await dbContext.CableReserves.AddAsync(reserve, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<AlertSyncChanges> SyncAlertsAsync(
        string scope,
        IReadOnlyList<MassOutageAlert> detectedAlerts,
        CancellationToken ct)
    {
        var existing = await dbContext.MassOutageAlerts
            .Where(a => a.IsActive && a.Scope == scope)
            .ToListAsync(ct);

        var detectedRefs = detectedAlerts
            .Select(a => a.ReferenceId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var newlyResolved = new List<MassOutageAlert>();
        var pendingNotification = new List<MassOutageAlert>();

        foreach (var current in existing)
        {
            if (!detectedRefs.Contains(current.ReferenceId))
            {
                current.IsActive = false;
                current.ResolvedUtc = DateTime.UtcNow;
                newlyResolved.Add(current);
            }
        }

        foreach (var alert in detectedAlerts)
        {
            var match = existing.FirstOrDefault(a =>
                string.Equals(a.ReferenceId, alert.ReferenceId, StringComparison.OrdinalIgnoreCase));

            if (match is not null)
            {
                match.Cause = alert.Cause;
                match.AffectedOnus = alert.AffectedOnus;
                match.TotalOnus = alert.TotalOnus;
                match.ReferenceName = alert.ReferenceName;
                match.Latitude = alert.Latitude;
                match.Longitude = alert.Longitude;

                if (!match.TelegramNotified)
                {
                    pendingNotification.Add(match);
                }
            }
            else
            {
                alert.TelegramNotified = false;
                await dbContext.MassOutageAlerts.AddAsync(alert, ct);
                pendingNotification.Add(alert);
            }
        }

        await dbContext.SaveChangesAsync(ct);
        return new AlertSyncChanges(pendingNotification, newlyResolved);
    }

    public async Task<AlertSyncChanges> UpsertSingleAlertAsync(MassOutageAlert alert, CancellationToken ct)
    {
        var existing = await dbContext.MassOutageAlerts.FirstOrDefaultAsync(
            a => a.IsActive && a.Scope == alert.Scope && a.ReferenceId == alert.ReferenceId,
            ct);

        var pending = new List<MassOutageAlert>();

        if (existing is not null)
        {
            existing.Cause = alert.Cause;
            existing.AffectedOnus = alert.AffectedOnus;
            existing.TotalOnus = alert.TotalOnus;
            existing.ReferenceName = alert.ReferenceName;
            existing.Latitude = alert.Latitude;
            existing.Longitude = alert.Longitude;

            if (!existing.TelegramNotified)
            {
                pending.Add(existing);
            }
        }
        else
        {
            alert.TelegramNotified = false;
            await dbContext.MassOutageAlerts.AddAsync(alert, ct);
            pending.Add(alert);
        }

        await dbContext.SaveChangesAsync(ct);
        return new AlertSyncChanges(pending, []);
    }

    public async Task<MassOutageAlert?> ResolveAlertAsync(
        string scope,
        string referenceId,
        CancellationToken ct)
    {
        var existing = await dbContext.MassOutageAlerts.FirstOrDefaultAsync(
            a => a.IsActive && a.Scope == scope && a.ReferenceId == referenceId,
            ct);

        if (existing is null)
        {
            return null;
        }

        existing.IsActive = false;
        existing.ResolvedUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(ct);
        return existing;
    }

    public async Task MarkAlertTelegramNotifiedAsync(Guid alertId, CancellationToken ct)
    {
        var alert = await dbContext.MassOutageAlerts.FirstOrDefaultAsync(a => a.Id == alertId, ct);
        if (alert is null || alert.TelegramNotified)
        {
            return;
        }

        alert.TelegramNotified = true;
        await dbContext.SaveChangesAsync(ct);
    }

    private async Task UpsertOltsAsync(IReadOnlyList<Olt> incomingOlts, CancellationToken ct)
    {
        var existingList = await dbContext.Olts.ToListAsync(ct);
        var existingByKey = existingList.ToDictionary(o => o.SmartOltId, StringComparer.OrdinalIgnoreCase);
        var incomingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var incoming in incomingOlts)
        {
            if (string.IsNullOrWhiteSpace(incoming.SmartOltId) || !incomingKeys.Add(incoming.SmartOltId))
            {
                continue;
            }

            if (existingByKey.TryGetValue(incoming.SmartOltId, out var current))
            {
                current.Name = incoming.Name;
                current.HardwareVersion = incoming.HardwareVersion;
                current.IpAddress = incoming.IpAddress;
                current.SubscriptionExpired = incoming.SubscriptionExpired;
            }
            else
            {
                await dbContext.Olts.AddAsync(incoming, ct);
            }
        }

        var stale = existingList.Where(e => !incomingKeys.Contains(e.SmartOltId)).ToList();
        if (stale.Count > 0)
        {
            dbContext.Olts.RemoveRange(stale);
        }
    }

    private async Task UpsertNapBoxesAsync(IReadOnlyList<NapBox> incomingNaps, CancellationToken ct)
    {
        var existingList = await dbContext.NapBoxes.ToListAsync(ct);
        var existingByKey = existingList
            .Where(n => !n.IsManual && !string.IsNullOrWhiteSpace(n.SmartOltOdbId))
            .GroupBy(n => n.SmartOltOdbId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var incomingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var incoming in incomingNaps)
        {
            if (string.IsNullOrWhiteSpace(incoming.SmartOltOdbId) || !incomingKeys.Add(incoming.SmartOltOdbId))
            {
                continue;
            }

            if (existingByKey.TryGetValue(incoming.SmartOltOdbId, out var current))
            {
                current.ExternalId = incoming.ExternalId;
                current.Name = incoming.Name;
                current.ZoneId = incoming.ZoneId;
                current.ZoneName = incoming.ZoneName;
                current.Latitude = incoming.Latitude ?? current.Latitude;
                current.Longitude = incoming.Longitude ?? current.Longitude;
                current.PortCapacity = incoming.PortCapacity;
                current.FieldNote = incoming.FieldNote;
                current.UpdatedUtc = incoming.UpdatedUtc;
            }
            else
            {
                await dbContext.NapBoxes.AddAsync(incoming, ct);
            }
        }

        var stale = existingList
            .Where(e => !e.IsManual &&
                        !string.IsNullOrWhiteSpace(e.SmartOltOdbId) &&
                        !incomingKeys.Contains(e.SmartOltOdbId))
            .ToList();
        if (stale.Count > 0)
        {
            dbContext.NapBoxes.RemoveRange(stale);
        }
    }

    private async Task UpsertCabinetsAsync(IReadOnlyList<DistributionCabinet> incomingCabinets, CancellationToken ct)
    {
        var existingList = await dbContext.DistributionCabinets.ToListAsync(ct);
        var existingByKey = existingList.ToDictionary(c => c.SmartOltCabinetId, StringComparer.OrdinalIgnoreCase);
        var incomingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var incoming in incomingCabinets)
        {
            if (string.IsNullOrWhiteSpace(incoming.SmartOltCabinetId) || !incomingKeys.Add(incoming.SmartOltCabinetId))
            {
                continue;
            }

            if (existingByKey.TryGetValue(incoming.SmartOltCabinetId, out var current))
            {
                current.Name = incoming.Name;
                current.Address = incoming.Address;
                current.Note = incoming.Note;
                current.Latitude = incoming.Latitude;
                current.Longitude = incoming.Longitude;
            }
            else
            {
                await dbContext.DistributionCabinets.AddAsync(incoming, ct);
            }
        }

        var stale = existingList.Where(e => !incomingKeys.Contains(e.SmartOltCabinetId)).ToList();
        if (stale.Count > 0)
        {
            dbContext.DistributionCabinets.RemoveRange(stale);
        }
    }

    private async Task UpsertOnusAsync(IReadOnlyList<Onu> incomingOnus, CancellationToken ct)
    {
        var existingList = await dbContext.Onus.ToListAsync(ct);
        var existingByKey = existingList.ToDictionary(o => o.UniqueExternalId, StringComparer.OrdinalIgnoreCase);
        var incomingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var incoming in incomingOnus)
        {
            if (string.IsNullOrWhiteSpace(incoming.UniqueExternalId) || !incomingKeys.Add(incoming.UniqueExternalId))
            {
                continue;
            }

            if (existingByKey.TryGetValue(incoming.UniqueExternalId, out var current))
            {
                current.SerialNumber = incoming.SerialNumber;
                current.CustomerName = incoming.CustomerName;
                current.Address = incoming.Address;
                current.SmartOltOltId = incoming.SmartOltOltId;
                current.OltName = incoming.OltName;
                current.Board = incoming.Board;
                current.Port = incoming.Port;
                current.OnuIndex = incoming.OnuIndex;
                current.SmartOltOdbId = incoming.SmartOltOdbId;
                current.OdbName = incoming.OdbName;
                current.OdbPort = incoming.OdbPort;
                current.SealNumber = incoming.SealNumber;
                current.Status = incoming.Status;
                current.SignalQuality = incoming.SignalQuality;
                current.Signal1310Dbm = incoming.Signal1310Dbm;
                current.Signal1490Dbm = incoming.Signal1490Dbm;
                current.Latitude = incoming.Latitude;
                current.Longitude = incoming.Longitude;
                current.LastStatusChangeUtc = incoming.LastStatusChangeUtc;
            }
            else
            {
                await dbContext.Onus.AddAsync(incoming, ct);
            }
        }

        var stale = existingList.Where(e => !incomingKeys.Contains(e.UniqueExternalId)).ToList();
        if (stale.Count > 0)
        {
            dbContext.Onus.RemoveRange(stale);
        }
    }
}
