using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VisorFtth.Application.Common;
using VisorFtth.Application.SmartOltSync;
using VisorFtth.Domain.OpticalNetwork;
using VisorFtth.Domain.OutsidePlant;
using VisorFtth.Domain.Tenants;
using VisorFtth.Domain.Tickets;
using VisorFtth.Infrastructure.MultiTenancy;
using VisorFtth.Infrastructure.Persistence;

namespace VisorFtth.Infrastructure.BackgroundWorkers;

public sealed class SmartOltSyncWorker(
    IServiceScopeFactory scopeFactory,
    IHostEnvironment hostEnvironment,
    ILogger<SmartOltSyncWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await SeedDemoAndSyncAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var jitterSeconds = Random.Shared.Next(30, 120);
            await Task.Delay(TimeSpan.FromMinutes(30) + TimeSpan.FromSeconds(jitterSeconds), stoppingToken);
            await SyncActiveTenantsAsync(stoppingToken);
        }
    }

    private async Task SeedDemoAndSyncAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FtthDbContext>();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var encryption = scope.ServiceProvider.GetRequiredService<IEncryptionService>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasherService>();

        if (!hostEnvironment.IsDevelopment() || db.Database.IsRelational())
        {
            await SyncActiveTenantsAsync(ct);
            return;
        }

        var tenantExists = await db.Tenants.AnyAsync(t => t.Id == TenantContext.DemoTenantId, ct);
        if (!tenantExists)
        {
            db.Tenants.Add(new Tenant
            {
                Id = TenantContext.DemoTenantId,
                Name = "FibraAndes ISP Demo",
                Subdomain = "fibraandes",
                IsActive = true,
                DefaultNapPortCapacity = 8
            });

            db.TenantIntegrations.Add(new TenantIntegration
            {
                TenantId = TenantContext.DemoTenantId,
                SmartOltBaseUrl = "https://fibraandes.smartolt.com",
                EncryptedSmartOltApiKey = encryption.Encrypt("mock-read-only-token"),
                UseLocalMock = true
            });

            tenantContext.SetTenant(TenantContext.DemoTenantId);

            db.FiberRoutes.AddRange(DemoStreetRoutes.Build(TenantContext.DemoTenantId));

            db.CableReserves.AddRange(
                new CableReserve
                {
                    TenantId = TenantContext.DemoTenantId,
                    Label = "RES-P014",
                    LengthMeters = 60,
                    Latitude = -12.1214,
                    Longitude = -77.0301,
                    Note = "Poste de concreto esquina Av. Pardo"
                },
                new CableReserve
                {
                    TenantId = TenantContext.DemoTenantId,
                    Label = "RES-P029",
                    LengthMeters = 80,
                    Latitude = -12.1252,
                    Longitude = -77.0268,
                    Note = "Reserva de empalme manga M-04"
                });

            await db.SaveChangesAsync(ct);
        }

        var demoUsers = new (string Email, string FullName, string Password, UserRole Role)[]
        {
            ("admin@fibraandes.demo", "Administrador Demo", "AdminDemo2026!", UserRole.IspAdmin),
            ("noc@fibraandes.demo", "Lucía Paredes", "Demo2026!", UserRole.NocOperator),
            ("carlos@fibraandes.demo", "Carlos Mendoza", "Demo2026!", UserRole.FieldTechnician),
            ("diego@fibraandes.demo", "Diego Quispe", "Demo2026!", UserRole.FieldTechnician),
            ("sofia@fibraandes.demo", "Sofía Rojas", "Demo2026!", UserRole.SalesRep)
        };

        var existingEmails = await db.Users
            .IgnoreQueryFilters()
            .Select(u => u.Email)
            .ToListAsync(ct);
        var existingSet = new HashSet<string>(existingEmails, StringComparer.OrdinalIgnoreCase);

        var addedUsers = false;
        foreach (var item in demoUsers)
        {
            if (existingSet.Contains(item.Email))
            {
                continue;
            }

            db.Users.Add(new User
            {
                TenantId = TenantContext.DemoTenantId,
                Email = item.Email,
                FullName = item.FullName,
                PasswordHash = passwordHasher.HashPassword(item.Password),
                Role = item.Role,
                IsActive = true
            });
            addedUsers = true;
        }

        if (addedUsers)
        {
            await db.SaveChangesAsync(ct);
        }

        await SyncActiveTenantsAsync(ct);
        await SeedDemoTopologyLinksAsync(ct);
        await SeedDemoSignalHistoryAsync(ct);
        await SeedDemoTicketsAsync(ct);
    }

    private async Task SeedDemoTicketsAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FtthDbContext>();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenantContext.SetTenant(TenantContext.DemoTenantId);

        if (await db.SupportTickets.AnyAsync(ct))
        {
            return;
        }

        var carlos = await db.Users.FirstOrDefaultAsync(u => u.Email == "carlos@fibraandes.demo", ct);
        var diego = await db.Users.FirstOrDefaultAsync(u => u.Email == "diego@fibraandes.demo", ct);
        var lucia = await db.Users.FirstOrDefaultAsync(u => u.Email == "noc@fibraandes.demo", ct);

        var naps = await db.NapBoxes.OrderBy(n => n.Name).ToListAsync(ct);
        var firstNap = naps.FirstOrDefault();
        var secondNap = naps.Skip(1).FirstOrDefault() ?? firstNap;
        var thirdNap = naps.Skip(2).FirstOrDefault() ?? firstNap;
        var now = DateTime.UtcNow;

        db.SupportTickets.AddRange(
            new SupportTicket
            {
                TenantId = TenantContext.DemoTenantId,
                Code = "TK-0001",
                Title = "Cliente sin señal óptica (LOS rojo intermitente)",
                Description = "Reporta caída total desde las 08:30 tras paso de camión por la cuadra. Revisar drop desde poste esquina y conector en caja NAP.",
                Category = TicketCategory.Averia,
                Priority = TicketPriority.Critica,
                Status = TicketStatus.Abierto,
                NapBoxId = firstNap?.Id,
                CustomerName = "Jorge Luis Salas",
                CustomerPhone = "+51 987 451 203",
                Address = "Av. José Pardo 640, Dpto. 402 · Portón plomo",
                ScheduledVisitUtc = now.AddHours(2),
                ReferenceLabel = firstNap is not null ? $"{firstNap.Name} · Poste 14" : "Poste 14",
                Latitude = firstNap?.Latitude ?? -12.1194,
                Longitude = firstNap?.Longitude ?? -77.0312,
                AssignedToUserId = carlos?.Id,
                CreatedUtc = now.AddHours(-3)
            },
            new SupportTicket
            {
                TenantId = TenantContext.DemoTenantId,
                Code = "TK-0002",
                Title = "Instalación nueva fibra 300 Mbps residencial",
                Description = "Cliente solicita instalar router en sala del segundo piso. Llevar escalera de 8m y 70m de cable drop.",
                Category = TicketCategory.Instalacion,
                Priority = TicketPriority.Alta,
                Status = TicketStatus.Abierto,
                NapBoxId = secondNap?.Id,
                CustomerName = "Mariana Torres Vega",
                CustomerPhone = "+51 945 218 776",
                Address = "Calle Berlín 318 · Casa blanca con reja negra",
                ScheduledVisitUtc = now.AddHours(4),
                ReferenceLabel = secondNap is not null ? $"{secondNap.Name} · Puerto libre" : "Zona Norte",
                Latitude = secondNap?.Latitude ?? -12.1211,
                Longitude = secondNap?.Longitude ?? -77.0334,
                AssignedToUserId = null,
                CreatedUtc = now.AddHours(-2)
            },
            new SupportTicket
            {
                TenantId = TenantContext.DemoTenantId,
                Code = "TK-0003",
                Title = "Atenuación alta (-27.8 dBm) en horas pico",
                Description = "Se detecta potencia óptica degradada en monitoreo SmartOLT. Verificar macrocurvatura en roseta o limpieza de conector SC/APC.",
                Category = TicketCategory.Revision,
                Priority = TicketPriority.Alta,
                Status = TicketStatus.EnProceso,
                NapBoxId = thirdNap?.Id,
                CustomerName = "Estudio Contable Romero SAC",
                CustomerPhone = "+51 991 304 510",
                Address = "Av. Larco 812, Of. 301 · Edificio Pacífico",
                ScheduledVisitUtc = now.AddMinutes(45),
                ReferenceLabel = thirdNap is not null ? $"{thirdNap.Name} · Puerto 6" : "Av. Larco",
                Latitude = thirdNap?.Latitude ?? -12.1245,
                Longitude = thirdNap?.Longitude ?? -77.0291,
                AssignedToUserId = diego?.Id,
                CreatedUtc = now.AddHours(-5)
            },
            new SupportTicket
            {
                TenantId = TenantContext.DemoTenantId,
                Code = "TK-0004",
                Title = "Reubicación de roseta óptica en consultorio",
                Description = "Cliente remodeló recepción y necesita mover la ONU 6 metros hacia el rack interno.",
                Category = TicketCategory.Revision,
                Priority = TicketPriority.Media,
                Status = TicketStatus.EnProceso,
                NapBoxId = firstNap?.Id,
                CustomerName = "Clínica Dental Sonrisa",
                CustomerPhone = "+51 966 802 119",
                Address = "Calle Schell 224 · Piso 1 puerta vidrio",
                ScheduledVisitUtc = now.AddHours(1),
                ReferenceLabel = "Frente al parque Kennedy",
                Latitude = -12.1228,
                Longitude = -77.0282,
                AssignedToUserId = carlos?.Id,
                CreatedUtc = now.AddHours(-6)
            },
            new SupportTicket
            {
                TenantId = TenantContext.DemoTenantId,
                Code = "TK-0005",
                Title = "Cambio de conector dañado y fusión en mufla",
                Description = "Corte de drop por poda de árboles en vereda. Se requiere recableado parcial y prueba de velocidad.",
                Category = TicketCategory.Averia,
                Priority = TicketPriority.Alta,
                Status = TicketStatus.Resuelto,
                NapBoxId = secondNap?.Id,
                CustomerName = "Ricardo Navarro Díaz",
                CustomerPhone = "+51 974 112 890",
                Address = "Av. Benavides 510, Dpto. 201",
                ScheduledVisitUtc = now.AddDays(-1).AddHours(3),
                ReferenceLabel = secondNap is not null ? $"{secondNap.Name} · Puerto 3" : "Av. Benavides",
                Latitude = -12.1258,
                Longitude = -77.0274,
                AssignedToUserId = diego?.Id,
                WorkOutcome = "Servicio operativo y probado",
                ResolutionNote = "Se reemplazó tramo de cable drop cortado, se instaló nuevo conector SC/APC en caja NAP y se validó navegación a 295 Mbps simétricos.",
                FinalRxSignalDbm = -18.4,
                MaterialsUsedJson = "[{\"name\":\"Cable drop 1H\",\"quantity\":65,\"unit\":\"m\"},{\"name\":\"Conector SC/APC\",\"quantity\":2,\"unit\":\"und\"},{\"name\":\"Tensor / Herraje\",\"quantity\":2,\"unit\":\"und\"}]",
                CreatedUtc = now.AddDays(-1),
                ResolvedUtc = now.AddHours(-18)
            },
            new SupportTicket
            {
                TenantId = TenantContext.DemoTenantId,
                Code = "TK-0006",
                Title = "Instalación plan empresas 500 Mbps",
                Description = "Alta comercial con IP fija y puenteo hacia firewall del cliente.",
                Category = TicketCategory.Instalacion,
                Priority = TicketPriority.Media,
                Status = TicketStatus.Resuelto,
                NapBoxId = firstNap?.Id,
                CustomerName = "Cafetería Origen Miraflores",
                CustomerPhone = "+51 982 650 432",
                Address = "Calle Bolívar 165 · Local esquina",
                ScheduledVisitUtc = now.AddDays(-2).AddHours(2),
                ReferenceLabel = firstNap is not null ? $"{firstNap.Name} · Puerto 2" : "Calle Bolívar",
                Latitude = -12.1235,
                Longitude = -77.0308,
                AssignedToUserId = lucia?.Id ?? carlos?.Id,
                WorkOutcome = "Instalación completada con éxito",
                ResolutionNote = "Instalación completa desde NAP asignada, configuración de ONU en modo bridge y validación de señal óptica en rango óptimo.",
                FinalRxSignalDbm = -19.1,
                MaterialsUsedJson = "[{\"name\":\"Cable drop 1H\",\"quantity\":45,\"unit\":\"m\"},{\"name\":\"Roseta óptica\",\"quantity\":1,\"unit\":\"und\"},{\"name\":\"ONU / Router\",\"quantity\":1,\"unit\":\"und\"},{\"name\":\"Conector SC/APC\",\"quantity\":2,\"unit\":\"und\"}]",
                CreatedUtc = now.AddDays(-2),
                ResolvedUtc = now.AddDays(-1).AddHours(-20)
            });

        await db.SaveChangesAsync(ct);
    }

    private async Task SeedDemoTopologyLinksAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FtthDbContext>();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenantContext.SetTenant(TenantContext.DemoTenantId);

        var oltNorte = await db.Olts.FirstOrDefaultAsync(o => o.SmartOltId == "1", ct);
        var oltSur = await db.Olts.FirstOrDefaultAsync(o => o.SmartOltId == "2", ct);
        if (oltNorte is not null && !oltNorte.Latitude.HasValue)
        {
            oltNorte.Latitude = -12.1178;
            oltNorte.Longitude = -77.0326;
        }

        if (oltSur is not null && !oltSur.Latitude.HasValue)
        {
            oltSur.Latitude = -12.1268;
            oltSur.Longitude = -77.0265;
        }

        var gabNorte = await db.DistributionCabinets.FirstOrDefaultAsync(c => c.SmartOltCabinetId == "10", ct);
        var gabSur = await db.DistributionCabinets.FirstOrDefaultAsync(c => c.SmartOltCabinetId == "11", ct);
        var napN01 = await db.NapBoxes.FirstOrDefaultAsync(n => n.SmartOltOdbId == "101", ct);
        var napS01 = await db.NapBoxes.FirstOrDefaultAsync(n => n.SmartOltOdbId == "107", ct);

        var routes = await db.FiberRoutes.ToListAsync(ct);
        foreach (var route in routes)
        {
            if (route.IsLinked)
            {
                continue;
            }

            if (route.Name.Contains("Troncal", StringComparison.OrdinalIgnoreCase) &&
                oltNorte is not null && gabNorte is not null)
            {
                route.RouteType = "Troncal";
                route.OriginNodeType = TopologyNodeType.Olt;
                route.OriginNodeId = oltNorte.Id;
                route.TargetNodeType = TopologyNodeType.Cabinet;
                route.TargetNodeId = gabNorte.Id;
            }
            else if (route.Name.Contains("Anillo", StringComparison.OrdinalIgnoreCase) &&
                     gabNorte is not null && napN01 is not null)
            {
                route.RouteType = "Distribucion";
                route.OriginNodeType = TopologyNodeType.Cabinet;
                route.OriginNodeId = gabNorte.Id;
                route.TargetNodeType = TopologyNodeType.NapBox;
                route.TargetNodeId = napN01.Id;
                route.ParentCableReference = "Tubo 1 · Hilo Azul";
            }
            else if (route.Name.Contains("Ramal", StringComparison.OrdinalIgnoreCase) &&
                     gabSur is not null && napS01 is not null)
            {
                route.RouteType = "Distribucion";
                route.OriginNodeType = TopologyNodeType.Cabinet;
                route.OriginNodeId = gabSur.Id;
                route.TargetNodeType = TopologyNodeType.NapBox;
                route.TargetNodeId = napS01.Id;
                route.ParentCableReference = "Tubo 1 · Hilo Naranja";
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task SeedDemoSignalHistoryAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FtthDbContext>();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenantContext.SetTenant(TenantContext.DemoTenantId);

        var existingCount = await db.OnuSignalHistories.CountAsync(ct);
        if (existingCount > 40)
        {
            return;
        }

        var onus = await db.Onus
            .AsNoTracking()
            .Where(o => o.Signal1310Dbm.HasValue)
            .ToListAsync(ct);

        var now = DateTime.UtcNow;
        var samples = new List<OnuSignalHistory>();
        var offsets = new[] { -72, -48, -36, -24, -12, -4 };

        foreach (var onu in onus)
        {
            var base1310 = onu.Signal1310Dbm!.Value;
            var base1490 = onu.Signal1490Dbm ?? (base1310 - 0.5);
            for (var i = 0; i < offsets.Length; i++)
            {
                var drift = Math.Round((offsets.Length - 1 - i) * 0.18 + Math.Sin(i + base1310) * 0.25, 2);
                samples.Add(new OnuSignalHistory
                {
                    TenantId = TenantContext.DemoTenantId,
                    OnuId = onu.Id,
                    Signal1310Dbm = Math.Round(base1310 + drift, 2),
                    Signal1490Dbm = Math.Round(base1490 + drift, 2),
                    RecordedUtc = now.AddHours(offsets[i])
                });
            }
        }

        if (samples.Count > 0)
        {
            await db.OnuSignalHistories.AddRangeAsync(samples, ct);
            await db.SaveChangesAsync(ct);
        }
    }

    private async Task SyncActiveTenantsAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFtthRepository>();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var syncUseCases = scope.ServiceProvider.GetRequiredService<SmartOltSyncUseCases>();

        var tenants = await repository.ListActiveTenantsAsync(ct);
        foreach (var tenant in tenants)
        {
            tenantContext.SetTenant(tenant.Id);
            var result = await syncUseCases.SyncTenantInfrastructureAsync(ct);
            logger.LogInformation(
                "Tenant {Tenant} synced: {Naps} NAPs, {Onus} ONUs, {Alerts} active alerts.",
                tenant.Name,
                result.SyncedNaps,
                result.SyncedOnus,
                result.DetectedAlerts);
        }
    }
}
