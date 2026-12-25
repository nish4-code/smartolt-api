using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VisorFtth.Application.Auth;
using VisorFtth.Application.Common;
using VisorFtth.Application.Feasibility;
using VisorFtth.Application.OutageMonitoring;
using VisorFtth.Application.OutsidePlant;
using VisorFtth.Application.SmartOltSync;
using VisorFtth.Application.TenantAdministration;
using VisorFtth.Application.Tickets;
using VisorFtth.Infrastructure.BackgroundWorkers;
using VisorFtth.Infrastructure.MultiTenancy;
using VisorFtth.Infrastructure.Notifications;
using VisorFtth.Infrastructure.Persistence;
using VisorFtth.Infrastructure.SmartOlt;
using VisorFtth.Infrastructure.Storage;

namespace VisorFtth.Infrastructure;

public static class DependencyInjection
{
    private const string DevEncryptionSeedFallback = "visor-ftth-dev-aes256-seed-key";
    private const string DevJwtSigningKeyFallback = "visor-ftth-dev-jwt-signing-key-min-32-chars-2026";

    public static JwtOptions ResolveJwtOptions(IConfiguration configuration, bool isDevelopment)
    {
        var signingKey = configuration["Security:JwtSigningKey"];
        if (string.IsNullOrWhiteSpace(signingKey))
        {
            if (!isDevelopment)
            {
                throw new InvalidOperationException(
                    "Security:JwtSigningKey must be configured via environment variable in non-Development environments.");
            }

            signingKey = DevJwtSigningKeyFallback;
        }

        if (signingKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Security:JwtSigningKey must be at least 32 characters long.");
        }

        var issuer = configuration["Security:JwtIssuer"];
        var audience = configuration["Security:JwtAudience"];
        var expirationMinutes = int.TryParse(configuration["Security:JwtExpirationMinutes"], out var parsedMinutes)
            ? parsedMinutes
            : 480;

        return new JwtOptions(
            signingKey,
            string.IsNullOrWhiteSpace(issuer) ? "VisorFtth.Api" : issuer,
            string.IsNullOrWhiteSpace(audience) ? "VisorFtth.Client" : audience,
            expirationMinutes);
    }

    public static IServiceCollection AddVisorFtthInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var encryptionSeed = configuration["Security:EncryptionSeed"];

        if (string.IsNullOrWhiteSpace(encryptionSeed))
        {
            if (!isDevelopment)
            {
                throw new InvalidOperationException(
                    "Security:EncryptionSeed must be configured via environment variable in non-Development environments.");
            }

            encryptionSeed = DevEncryptionSeedFallback;
        }
        else if (!isDevelopment &&
                 string.Equals(encryptionSeed, DevEncryptionSeedFallback, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Security:EncryptionSeed cannot use the development placeholder in non-Development environments.");
        }

        var jwtOptions = ResolveJwtOptions(configuration, isDevelopment);

        services.AddScoped<ITenantContext, TenantContext>();
        services.AddSingleton<IEncryptionService>(_ => new AesEncryptionService(encryptionSeed));
        services.AddSingleton<IPasswordHasherService, Pbkdf2PasswordHasherService>();
        services.AddSingleton(jwtOptions);
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<FtthDbContext>(options => options.UseNpgsql(connectionString));
        }
        else
        {
            services.AddDbContext<FtthDbContext>(options => options.UseInMemoryDatabase("VisorFtthLocalDb"));
        }

        services.AddHttpClient("SmartOltReadOnly", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(25);
        });

        services.AddHttpClient("SmartOltSse", client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
        });

        services.AddHttpClient("TelegramBot", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        services.AddHttpClient("OutageWebhook", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        var uploadsPath = configuration["Storage:UploadsPath"]
            ?? Path.Combine(AppContext.BaseDirectory, "data", "uploads");

        services.AddScoped<IFtthRepository, EfFtthRepository>();
        services.AddSingleton<IFieldPhotoStorage>(_ => new LocalFieldPhotoStorage(uploadsPath));
        services.AddSingleton<ISmartOltQuotaGuard, InMemorySmartOltQuotaGuard>();
        services.AddSingleton<MockSmartOltGateway>();
        services.AddSingleton<SmartOltHttpClient>();
        services.AddScoped<ISmartOltGateway, RoutingSmartOltGateway>();
        services.AddSingleton<ITelegramNotifier, TelegramBotNotifier>();
        services.AddSingleton<IWebhookOutageNotifier, WebhookOutageNotifier>();

        services.AddScoped<AuthUseCases>();
        services.AddScoped<OutsidePlantUseCases>();
        services.AddScoped<FieldTechnicalSheetUseCases>();
        services.AddScoped<CheckCoverageByCoordinatesHandler>();
        services.AddScoped<OutageMonitoringUseCases>();
        services.AddScoped<SmartOltSyncUseCases>();
        services.AddScoped<TenantAdministrationUseCases>();
        services.AddScoped<TenantUsersUseCases>();
        services.AddScoped<TicketUseCases>();

        services.AddHostedService<SmartOltSyncWorker>();
        services.AddHostedService<SmartOltEventStreamWorker>();

        return services;
    }
}
