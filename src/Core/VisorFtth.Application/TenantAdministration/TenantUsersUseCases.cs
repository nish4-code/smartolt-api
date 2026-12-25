using VisorFtth.Application.Common;
using VisorFtth.Domain.Tenants;
using VisorFtth.Domain.Tickets;

namespace VisorFtth.Application.TenantAdministration;

public sealed record TenantUserDto(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    bool IsActive,
    DateTime CreatedUtc,
    int AssignedOpenTicketsCount,
    int ResolvedTicketsCount,
    int TotalAssignedTicketsCount);

public sealed record CreateTenantUserRequest(
    string Email,
    string FullName,
    string Password,
    UserRole Role);

public sealed record UpdateTenantUserRequest(
    string FullName,
    UserRole Role,
    string? NewPassword);

public sealed record SetTenantUserActiveRequest(bool IsActive);

public sealed record TenantUserOperationOutcome(
    bool Success,
    bool NotFound,
    TenantUserDto? User,
    string? ErrorMessage);

public sealed class TenantUsersUseCases(
    IFtthRepository repository,
    ITenantContext tenantContext,
    IPasswordHasherService passwordHasher)
{
    public async Task<IReadOnlyList<TenantUserDto>> ListUsersAsync(CancellationToken ct)
    {
        var users = await repository.ListTenantUsersAsync(ct);
        var tickets = await repository.ListTicketsAsync(null, null, null, ct);

        var statsByUser = tickets
            .Where(t => t.AssignedToUserId.HasValue)
            .GroupBy(t => t.AssignedToUserId!.Value)
            .ToDictionary(
                g => g.Key,
                g => (
                    Open: g.Count(t => t.Status != TicketStatus.Resuelto),
                    Resolved: g.Count(t => t.Status == TicketStatus.Resuelto),
                    Total: g.Count()));

        return users
            .OrderByDescending(u => u.IsActive)
            .ThenBy(u => u.FullName)
            .Select(u =>
            {
                var stats = statsByUser.GetValueOrDefault(u.Id);
                return Map(u, stats.Open, stats.Resolved, stats.Total);
            })
            .ToList();
    }

    public async Task<TenantUserOperationOutcome> CreateUserAsync(
        CreateTenantUserRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
        {
            return new TenantUserOperationOutcome(false, false, null, "Ingresa un correo electrónico válido.");
        }

        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            return new TenantUserOperationOutcome(false, false, null, "Ingresa el nombre completo del usuario.");
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            return new TenantUserOperationOutcome(
                false,
                false,
                null,
                "La contraseña debe tener al menos 8 caracteres.");
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var existing = await repository.GetUserByEmailAcrossTenantsAsync(normalizedEmail, ct);
        if (existing is not null)
        {
            return new TenantUserOperationOutcome(
                false,
                false,
                null,
                "Ya existe un usuario registrado con ese correo electrónico.");
        }

        var user = new User
        {
            TenantId = tenantContext.CurrentTenantId,
            Email = normalizedEmail,
            FullName = request.FullName.Trim(),
            PasswordHash = passwordHasher.HashPassword(request.Password),
            Role = request.Role,
            IsActive = true,
            CreatedUtc = DateTime.UtcNow
        };

        await repository.AddUserAsync(user, ct);
        return new TenantUserOperationOutcome(true, false, Map(user, 0, 0, 0), null);
    }

    public async Task<TenantUserOperationOutcome> UpdateUserAsync(
        Guid targetUserId,
        UpdateTenantUserRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            return new TenantUserOperationOutcome(false, false, null, "Ingresa el nombre completo del usuario.");
        }

        if (!string.IsNullOrWhiteSpace(request.NewPassword) && request.NewPassword.Trim().Length < 8)
        {
            return new TenantUserOperationOutcome(
                false,
                false,
                null,
                "La nueva contraseña debe tener al menos 8 caracteres.");
        }

        var user = await repository.GetUserByIdAsync(targetUserId, ct);
        if (user is null)
        {
            return new TenantUserOperationOutcome(false, true, null, "Usuario no encontrado.");
        }

        user.FullName = request.FullName.Trim();
        user.Role = request.Role;

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            user.PasswordHash = passwordHasher.HashPassword(request.NewPassword.Trim());
        }

        await repository.UpdateUserAsync(user, ct);

        var tickets = await repository.ListTicketsAsync(null, user.Id, null, ct);
        var openCount = tickets.Count(t => t.Status != TicketStatus.Resuelto);
        var resolvedCount = tickets.Count(t => t.Status == TicketStatus.Resuelto);

        return new TenantUserOperationOutcome(true, false, Map(user, openCount, resolvedCount, tickets.Count), null);
    }

    public async Task<TenantUserOperationOutcome> SetUserActiveAsync(
        Guid targetUserId,
        Guid actingUserId,
        bool isActive,
        CancellationToken ct)
    {
        if (targetUserId == actingUserId && !isActive)
        {
            return new TenantUserOperationOutcome(
                false,
                false,
                null,
                "No puedes desactivar tu propia cuenta de administrador.");
        }

        var user = await repository.GetUserByIdAsync(targetUserId, ct);
        if (user is null)
        {
            return new TenantUserOperationOutcome(false, true, null, "Usuario no encontrado.");
        }

        user.IsActive = isActive;
        await repository.UpdateUserAsync(user, ct);

        var tickets = await repository.ListTicketsAsync(null, user.Id, null, ct);
        var openCount = tickets.Count(t => t.Status != TicketStatus.Resuelto);
        var resolvedCount = tickets.Count(t => t.Status == TicketStatus.Resuelto);

        return new TenantUserOperationOutcome(true, false, Map(user, openCount, resolvedCount, tickets.Count), null);
    }

    private static TenantUserDto Map(User user, int openTickets, int resolvedTickets, int totalTickets) =>
        new(
            user.Id,
            user.Email,
            user.FullName,
            user.Role.ToString(),
            user.IsActive,
            user.CreatedUtc,
            openTickets,
            resolvedTickets,
            totalTickets);
}
