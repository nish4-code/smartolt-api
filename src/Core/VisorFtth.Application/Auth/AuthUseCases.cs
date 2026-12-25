using VisorFtth.Application.Common;

namespace VisorFtth.Application.Auth;

public sealed record LoginRequest(string Email, string Password);

public sealed record AuthenticatedUserDto(
    Guid UserId,
    Guid TenantId,
    string TenantName,
    string Email,
    string FullName,
    string Role);

public sealed record LoginResponseDto(
    string AccessToken,
    DateTime ExpiresUtc,
    AuthenticatedUserDto User);

public sealed class AuthUseCases(
    IFtthRepository repository,
    IPasswordHasherService passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator)
{
    public async Task<LoginResponseDto?> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return null;
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await repository.GetUserByEmailAcrossTenantsAsync(normalizedEmail, ct);
        if (user is null || !user.IsActive)
        {
            return null;
        }

        if (!passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            return null;
        }

        var tenant = await repository.GetTenantAsync(user.TenantId, ct);
        if (tenant is null || !tenant.IsActive)
        {
            return null;
        }

        var issued = jwtTokenGenerator.GenerateToken(user, tenant.Name);
        var userDto = new AuthenticatedUserDto(
            user.Id,
            user.TenantId,
            tenant.Name,
            user.Email,
            user.FullName,
            user.Role.ToString());

        return new LoginResponseDto(issued.AccessToken, issued.ExpiresUtc, userDto);
    }

    public async Task<AuthenticatedUserDto?> GetCurrentUserAsync(Guid userId, CancellationToken ct)
    {
        var user = await repository.GetUserByIdAsync(userId, ct);
        if (user is null || !user.IsActive)
        {
            return null;
        }

        var tenant = await repository.GetTenantAsync(user.TenantId, ct);
        if (tenant is null || !tenant.IsActive)
        {
            return null;
        }

        return new AuthenticatedUserDto(
            user.Id,
            user.TenantId,
            tenant.Name,
            user.Email,
            user.FullName,
            user.Role.ToString());
    }
}
