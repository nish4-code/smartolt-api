using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using VisorFtth.Application.Auth;
using VisorFtth.Application.Common;
using VisorFtth.Application.Feasibility;
using VisorFtth.Application.OutageMonitoring;
using VisorFtth.Application.OutsidePlant;
using VisorFtth.Application.SmartOltSync;
using VisorFtth.Application.TenantAdministration;
using VisorFtth.Application.Tickets;
using VisorFtth.Domain.Monitoring;
using VisorFtth.Domain.OutsidePlant;
using VisorFtth.Domain.Tenants;
using VisorFtth.Domain.Tickets;
using VisorFtth.Infrastructure;
using VisorFtth.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);
var isDevelopment = builder.Environment.IsDevelopment();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddVisorFtthInfrastructure(builder.Configuration, isDevelopment);

var jwtOptions = DependencyInjection.ResolveJwtOptions(builder.Configuration, isDevelopment);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization();

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()?
    .Where(o => !string.IsNullOrWhiteSpace(o))
    .Select(o => o.Trim().TrimEnd('/'))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray() ?? [];

if (allowedOrigins.Length == 0 && isDevelopment)
{
    allowedOrigins = ["http://localhost:5173", "http://127.0.0.1:5173"];
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Visor FTTH Multi-Tenant API",
        Version = "v1",
        Description = "FTTH outside plant, commercial feasibility, and real-time outage monitoring API over SmartOLT (read-only)."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<FtthDbContext>();
    if (dbContext.Database.IsRelational())
    {
        await dbContext.Database.MigrateAsync();
    }
}

app.UseCors("FrontendPolicy");

if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        if (!context.Request.Path.Equals("/swagger/v1/swagger.json", StringComparison.OrdinalIgnoreCase))
        {
            await next();
            return;
        }

        var originalBody = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        await next();
        buffer.Position = 0;
        using var reader = new StreamReader(buffer);
        var json = await reader.ReadToEndAsync();
        var normalized = json.Replace("\"openapi\": \"3.0.4\"", "\"openapi\": \"3.0.3\"", StringComparison.Ordinal);
        var bytes = Encoding.UTF8.GetBytes(normalized);
        context.Response.Body = originalBody;
        context.Response.ContentLength = bytes.Length;
        await originalBody.WriteAsync(bytes);
    });

    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Visor FTTH API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var tenantClaim = context.User.FindFirst("tenant_id")?.Value;
        if (!Guid.TryParse(tenantClaim, out var parsedTenant) || parsedTenant == Guid.Empty)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var tenantContext = context.RequestServices.GetRequiredService<ITenantContext>();
        tenantContext.SetTenant(parsedTenant);
    }

    await next();
});

var authGroup = app.MapGroup("/api/auth").WithTags("Auth");

authGroup.MapPost("/login", async (
    LoginRequest request,
    AuthUseCases useCases,
    CancellationToken ct) =>
{
    var result = await useCases.LoginAsync(request, ct);
    return result is null
        ? Results.Json(
            new { message = "Credenciales inválidas o usuario inactivo." },
            statusCode: StatusCodes.Status401Unauthorized)
        : Results.Ok(result);
})
    .AllowAnonymous()
    .Produces<LoginResponseDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status401Unauthorized);

authGroup.MapGet("/me", async (
    ClaimsPrincipal principal,
    AuthUseCases useCases,
    CancellationToken ct) =>
{
    var subClaim = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
    if (!Guid.TryParse(subClaim, out var userId))
    {
        return Results.Unauthorized();
    }

    var user = await useCases.GetCurrentUserAsync(userId, ct);
    return user is null ? Results.Unauthorized() : Results.Ok(user);
})
    .RequireAuthorization()
    .Produces<AuthenticatedUserDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status401Unauthorized);

var outsidePlantGroup = app.MapGroup("/api/outside-plant")
    .WithTags("OutsidePlant")
    .RequireAuthorization();

outsidePlantGroup.MapGet("/map", async (OutsidePlantUseCases useCases, CancellationToken ct) =>
    Results.Ok(await useCases.GetMapAsync(ct)))
    .Produces<OutsidePlantMapDto>(StatusCodes.Status200OK);

outsidePlantGroup.MapGet("/onus/geojson", async (OutsidePlantUseCases useCases, CancellationToken ct) =>
    Results.Ok(await useCases.GetOnusGeoJsonAsync(ct)))
    .Produces<OnuGeoJsonCollectionDto>(StatusCodes.Status200OK);

outsidePlantGroup.MapGet("/naps/{napId:guid}/ports", async (Guid napId, OutsidePlantUseCases useCases, CancellationToken ct) =>
{
    var diagram = await useCases.GetNapPortDiagramAsync(napId, ct);
    return diagram is null ? Results.NotFound() : Results.Ok(diagram);
})
    .Produces<NapPortDiagramDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

outsidePlantGroup.MapPost("/naps", async (
    CreateNapBoxRequest request,
    OutsidePlantUseCases useCases,
    CancellationToken ct) =>
{
    try
    {
        var created = await useCases.CreateNapBoxAsync(request, ct);
        return Results.Created($"/api/outside-plant/naps/{created.NapId}/ports", created);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
    .Produces<NapPortDiagramDto>(StatusCodes.Status201Created)
    .Produces(StatusCodes.Status400BadRequest);

outsidePlantGroup.MapPatch("/naps/{napId:guid}", async (
    Guid napId,
    UpdateNapBoxRequest request,
    OutsidePlantUseCases useCases,
    CancellationToken ct) =>
{
    try
    {
        var updated = await useCases.UpdateNapBoxAsync(napId, request, ct);
        return updated is null ? Results.NotFound() : Results.Ok(updated);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
    .Produces<NapPortDiagramDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status404NotFound);

outsidePlantGroup.MapPatch("/naps/{napId:guid}/location", async (
    Guid napId,
    UpdateNapLocationRequest request,
    OutsidePlantUseCases useCases,
    CancellationToken ct) =>
{
    try
    {
        var updated = await useCases.UpdateNapLocationAsync(napId, request, ct);
        return updated is null ? Results.NotFound() : Results.Ok(updated);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
    .Produces<NapPortDiagramDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status404NotFound);

outsidePlantGroup.MapDelete("/naps/{napId:guid}", async (
    Guid napId,
    OutsidePlantUseCases useCases,
    CancellationToken ct) =>
{
    var outcome = await useCases.DeleteNapBoxAsync(napId, ct);
    if (outcome.NotFound)
    {
        return Results.NotFound();
    }

    if (!outcome.Success)
    {
        return Results.Conflict(new { message = outcome.ErrorMessage });
    }

    return Results.NoContent();
})
    .Produces(StatusCodes.Status204NoContent)
    .Produces(StatusCodes.Status404NotFound)
    .Produces(StatusCodes.Status409Conflict);

outsidePlantGroup.MapPatch("/naps/{napId:guid}/capacity", async (
    Guid napId,
    UpdateNapCapacityRequest request,
    OutsidePlantUseCases useCases,
    CancellationToken ct) =>
{
    var diagram = await useCases.UpdateNapCapacityAsync(napId, request, ct);
    return diagram is null ? Results.NotFound() : Results.Ok(diagram);
})
    .Produces<NapPortDiagramDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

outsidePlantGroup.MapPost("/fiber-routes", async (
    CreateFiberRouteRequest request,
    OutsidePlantUseCases useCases,
    CancellationToken ct) =>
{
    try
    {
        var created = await useCases.CreateFiberRouteAsync(request, ct);
        return Results.Created("/api/outside-plant/fiber-routes", created);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
    .Produces<FiberRouteDto>(StatusCodes.Status201Created)
    .Produces(StatusCodes.Status400BadRequest);

outsidePlantGroup.MapPatch("/fiber-routes/{routeId:guid}/topology", async (
    Guid routeId,
    UpdateFiberRouteTopologyRequest request,
    OutsidePlantUseCases useCases,
    CancellationToken ct) =>
{
    try
    {
        var updated = await useCases.UpdateFiberRouteTopologyAsync(routeId, request, ct);
        return updated is null ? Results.NotFound() : Results.Ok(updated);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
    .Produces<FiberRouteDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status404NotFound);

outsidePlantGroup.MapGet("/nodes/{nodeType}/{nodeId:guid}/trace-upstream", async (
    string nodeType,
    Guid nodeId,
    OutsidePlantUseCases useCases,
    CancellationToken ct) =>
{
    if (!Enum.TryParse<TopologyNodeType>(nodeType, true, out var parsedType))
    {
        return Results.BadRequest(new { message = "Tipo de nodo inválido. Usa Olt, Cabinet, Mufla o NapBox." });
    }

    var trace = await useCases.TraceNodeTopologyAsync(parsedType, nodeId, ct);
    return trace is null ? Results.NotFound() : Results.Ok(trace);
})
    .Produces<TopologyTraceResultDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status404NotFound);

outsidePlantGroup.MapPost("/cable-reserves", async (
    RegisterCableReserveRequest request,
    OutsidePlantUseCases useCases,
    CancellationToken ct) =>
    Results.Created("/api/outside-plant/cable-reserves", await useCases.RegisterCableReserveAsync(request, ct)))
    .Produces<CableReserveDto>(StatusCodes.Status201Created);

outsidePlantGroup.MapGet("/naps/{napId:guid}/technical-sheet", async (
    Guid napId,
    FieldTechnicalSheetUseCases useCases,
    CancellationToken ct) =>
{
    var sheet = await useCases.GetNapTechnicalSheetAsync(napId, ct);
    return sheet is null ? Results.NotFound() : Results.Ok(sheet);
})
    .Produces<NapTechnicalSheetDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

outsidePlantGroup.MapPut("/naps/{napId:guid}/technical-sheet", async (
    Guid napId,
    UpdateNapTechnicalSheetRequest request,
    FieldTechnicalSheetUseCases useCases,
    CancellationToken ct) =>
{
    try
    {
        var updated = await useCases.UpdateNapTechnicalSheetAsync(napId, request, ct);
        return updated is null ? Results.NotFound() : Results.Ok(updated);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
    .Produces<NapTechnicalSheetDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status404NotFound);

outsidePlantGroup.MapGet("/fiber-routes/{routeId:guid}/strands", async (
    Guid routeId,
    FieldTechnicalSheetUseCases useCases,
    CancellationToken ct) =>
{
    var strands = await useCases.GetFiberRouteStrandsAsync(routeId, ct);
    return strands is null ? Results.NotFound() : Results.Ok(strands);
})
    .Produces<FiberRouteStrandsDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

outsidePlantGroup.MapPatch("/fiber-routes/{routeId:guid}/strands", async (
    Guid routeId,
    UpdateFiberStrandsRequest request,
    FieldTechnicalSheetUseCases useCases,
    CancellationToken ct) =>
{
    var updated = await useCases.UpdateFiberStrandsAsync(routeId, request, ct);
    return updated is null ? Results.NotFound() : Results.Ok(updated);
})
    .Produces<FiberRouteStrandsDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

outsidePlantGroup.MapGet("/naps/{napId:guid}/photos", async (
    Guid napId,
    FieldTechnicalSheetUseCases useCases,
    CancellationToken ct) =>
    Results.Ok(await useCases.ListNapPhotosAsync(napId, ct)))
    .Produces<IReadOnlyList<FieldPhotoDto>>(StatusCodes.Status200OK);

outsidePlantGroup.MapPost("/naps/{napId:guid}/photos", async (
    Guid napId,
    HttpRequest httpRequest,
    ClaimsPrincipal principal,
    FieldTechnicalSheetUseCases useCases,
    CancellationToken ct) =>
{
    if (!httpRequest.HasFormContentType)
    {
        return Results.BadRequest(new { message = "Se requiere multipart/form-data para subir fotos." });
    }

    var form = await httpRequest.ReadFormAsync(ct);
    var file = form.Files.GetFile("file") ?? form.Files.FirstOrDefault();
    if (file is null)
    {
        return Results.BadRequest(new { message = "Debes adjuntar una imagen." });
    }

    var rawCategory = form["category"].ToString();
    var category = Enum.TryParse<FieldPhotoCategory>(rawCategory, true, out var parsedCategory)
        ? parsedCategory
        : FieldPhotoCategory.Interior;
    var note = form["note"].ToString();

    var subClaim = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
    Guid? uploadedByUserId = Guid.TryParse(subClaim, out var parsedUser) ? parsedUser : null;

    await using var stream = file.OpenReadStream();
    var outcome = await useCases.UploadNapPhotoAsync(
        napId,
        category,
        note,
        file.FileName,
        file.ContentType,
        file.Length,
        stream,
        uploadedByUserId,
        ct);

    if (outcome.NotFound)
    {
        return Results.NotFound();
    }

    if (!outcome.Success)
    {
        return Results.BadRequest(new { message = outcome.ErrorMessage });
    }

    return Results.Created($"/api/outside-plant/photos/{outcome.Photo!.Id}", outcome.Photo);
})
    .DisableAntiforgery()
    .Produces<FieldPhotoDto>(StatusCodes.Status201Created)
    .Produces(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status404NotFound);

outsidePlantGroup.MapGet("/photos/{photoId:guid}", async (
    Guid photoId,
    FieldTechnicalSheetUseCases useCases,
    CancellationToken ct) =>
{
    var result = await useCases.OpenPhotoStreamAsync(photoId, ct);
    return result is null
        ? Results.NotFound()
        : Results.File(result.Stream, result.ContentType, enableRangeProcessing: true);
})
    .Produces(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

outsidePlantGroup.MapDelete("/photos/{photoId:guid}", async (
    Guid photoId,
    FieldTechnicalSheetUseCases useCases,
    CancellationToken ct) =>
{
    var deleted = await useCases.DeletePhotoAsync(photoId, ct);
    return deleted ? Results.NoContent() : Results.NotFound();
})
    .Produces(StatusCodes.Status204NoContent)
    .Produces(StatusCodes.Status404NotFound);

var feasibilityGroup = app.MapGroup("/api/feasibility")
    .WithTags("Feasibility")
    .RequireAuthorization();

feasibilityGroup.MapPost("/coverage", async (
    CoverageCheckRequest request,
    CheckCoverageByCoordinatesHandler handler,
    CancellationToken ct) =>
    Results.Ok(await handler.ExecuteAsync(request, ct)))
    .Produces<FeasibilityResultDto>(StatusCodes.Status200OK);

feasibilityGroup.MapGet("/uncovered", async (
    int? limit,
    CheckCoverageByCoordinatesHandler handler,
    CancellationToken ct) =>
    Results.Ok(await handler.ListUncoveredDemandAsync(limit ?? 20, ct)))
    .Produces<IReadOnlyList<CoverageQueryLogDto>>(StatusCodes.Status200OK);

var opticalNetworkGroup = app.MapGroup("/api/optical-network")
    .WithTags("OpticalNetwork")
    .RequireAuthorization();

opticalNetworkGroup.MapGet("/onus", async (
    string? search,
    string? state,
    int? page,
    int? pageSize,
    OutsidePlantUseCases useCases,
    CancellationToken ct) =>
    Results.Ok(await useCases.ListOnusDirectoryAsync(search, state, page ?? 1, pageSize ?? 25, ct)))
    .Produces<PagedOnuDirectoryDto>(StatusCodes.Status200OK);

opticalNetworkGroup.MapPost("/onus/{onuExternalId}/refresh-signal", async (
    string onuExternalId,
    SmartOltSyncUseCases useCases,
    CancellationToken ct) =>
{
    var reading = await useCases.RefreshSingleOnuSignalAsync(onuExternalId, ct);
    return reading is null ? Results.NotFound() : Results.Ok(reading);
})
    .Produces<LiveOnuSignalDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

opticalNetworkGroup.MapGet("/onus/{onuId:guid}/signal-history", async (
    Guid onuId,
    int? days,
    SmartOltSyncUseCases useCases,
    CancellationToken ct) =>
{
    var history = await useCases.GetOnuSignalHistoryAsync(onuId, days ?? 7, ct);
    return history is null ? Results.NotFound() : Results.Ok(history);
})
    .Produces<OnuSignalHistoryDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

var outageGroup = app.MapGroup("/api/outage-monitoring")
    .WithTags("OutageMonitoring")
    .RequireAuthorization();

outageGroup.MapGet("/alerts", async (
    bool? includeResolved,
    OutageMonitoringUseCases useCases,
    CancellationToken ct) =>
    Results.Ok(await useCases.GetAlertsAsync(includeResolved ?? false, ct)))
    .Produces<IReadOnlyList<MassOutageAlert>>(StatusCodes.Status200OK);

outageGroup.MapPost("/simulate-outage", async (
    SimulateNapOutageRequest request,
    OutageMonitoringUseCases useCases,
    CancellationToken ct) =>
    Results.Ok(await useCases.SimulateNapOutageAsync(request, ct)))
    .Produces<IReadOnlyList<MassOutageAlert>>(StatusCodes.Status200OK);

var syncGroup = app.MapGroup("/api/smartolt-sync")
    .WithTags("SmartOltSync")
    .RequireAuthorization();

syncGroup.MapPost("/run", async (
    HttpContext httpContext,
    SmartOltSyncUseCases useCases,
    CancellationToken ct) =>
{
    var outcome = await useCases.TryManualSyncTenantInfrastructureAsync(ct);
    if (!outcome.Executed)
    {
        httpContext.Response.Headers.RetryAfter = outcome.RetryAfterSeconds.ToString();
        return Results.Json(
            new { message = outcome.Message, retryAfterSeconds = outcome.RetryAfterSeconds },
            statusCode: StatusCodes.Status429TooManyRequests);
    }

    return Results.Ok(outcome.Result);
})
    .Produces<SyncResultDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status429TooManyRequests);

var tenantsGroup = app.MapGroup("/api/tenant-administration")
    .WithTags("TenantAdministration")
    .RequireAuthorization();

tenantsGroup.MapGet("/config", async (TenantAdministrationUseCases useCases, CancellationToken ct) =>
{
    var config = await useCases.GetConfigAsync(ct);
    return config is null ? Results.NotFound() : Results.Ok(config);
})
    .Produces<TenantConfigDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

tenantsGroup.MapPut("/config", async (
    UpdateTenantConfigRequest request,
    TenantAdministrationUseCases useCases,
    CancellationToken ct) =>
{
    var outcome = await useCases.UpdateConfigAsync(request, ct);
    if (!outcome.Success)
    {
        return Results.BadRequest(new { message = outcome.ErrorMessage });
    }

    return outcome.Config is null ? Results.NotFound() : Results.Ok(outcome.Config);
})
    .Produces<TenantConfigDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status404NotFound);

tenantsGroup.MapPost("/test-connection", async (
    TestSmartOltConnectionRequest request,
    TenantAdministrationUseCases useCases,
    CancellationToken ct) =>
    Results.Ok(await useCases.TestConnectionAsync(request, ct)))
    .Produces<SmartOltConnectionTestDto>(StatusCodes.Status200OK);

var tenantUsersGroup = app.MapGroup("/api/tenant-administration/users")
    .WithTags("TenantUsers")
    .RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.IspAdmin)));

tenantUsersGroup.MapGet("/", async (TenantUsersUseCases useCases, CancellationToken ct) =>
    Results.Ok(await useCases.ListUsersAsync(ct)))
    .Produces<IReadOnlyList<TenantUserDto>>(StatusCodes.Status200OK);

tenantUsersGroup.MapPost("/", async (
    CreateTenantUserRequest request,
    TenantUsersUseCases useCases,
    CancellationToken ct) =>
{
    var outcome = await useCases.CreateUserAsync(request, ct);
    if (!outcome.Success)
    {
        return Results.BadRequest(new { message = outcome.ErrorMessage });
    }

    return Results.Created($"/api/tenant-administration/users/{outcome.User!.Id}", outcome.User);
})
    .Produces<TenantUserDto>(StatusCodes.Status201Created)
    .Produces(StatusCodes.Status400BadRequest);

tenantUsersGroup.MapPatch("/{userId:guid}", async (
    Guid userId,
    UpdateTenantUserRequest request,
    TenantUsersUseCases useCases,
    CancellationToken ct) =>
{
    var outcome = await useCases.UpdateUserAsync(userId, request, ct);
    if (outcome.NotFound)
    {
        return Results.NotFound();
    }

    if (!outcome.Success)
    {
        return Results.BadRequest(new { message = outcome.ErrorMessage });
    }

    return Results.Ok(outcome.User);
})
    .Produces<TenantUserDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status404NotFound);

tenantUsersGroup.MapPatch("/{userId:guid}/status", async (
    Guid userId,
    SetTenantUserActiveRequest request,
    ClaimsPrincipal principal,
    TenantUsersUseCases useCases,
    CancellationToken ct) =>
{
    var subClaim = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
    var actingUserId = Guid.TryParse(subClaim, out var parsed) ? parsed : Guid.Empty;

    var outcome = await useCases.SetUserActiveAsync(userId, actingUserId, request.IsActive, ct);
    if (outcome.NotFound)
    {
        return Results.NotFound();
    }

    if (!outcome.Success)
    {
        return Results.BadRequest(new { message = outcome.ErrorMessage });
    }

    return Results.Ok(outcome.User);
})
    .Produces<TenantUserDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status404NotFound);

var ticketsGroup = app.MapGroup("/api/tickets")
    .WithTags("Tickets")
    .RequireAuthorization();

ticketsGroup.MapGet("/", async (
    TicketStatus? status,
    Guid? assignedToUserId,
    string? search,
    TicketUseCases useCases,
    CancellationToken ct) =>
    Results.Ok(await useCases.ListTicketsAsync(status, assignedToUserId, search, ct)))
    .Produces<IReadOnlyList<SupportTicketDto>>(StatusCodes.Status200OK);

ticketsGroup.MapGet("/assignees", async (TicketUseCases useCases, CancellationToken ct) =>
    Results.Ok(await useCases.ListAssigneesAsync(ct)))
    .Produces<IReadOnlyList<TicketAssigneeDto>>(StatusCodes.Status200OK);

ticketsGroup.MapPost("/", async (
    CreateTicketRequest request,
    TicketUseCases useCases,
    CancellationToken ct) =>
{
    try
    {
        var created = await useCases.CreateTicketAsync(request, ct);
        return Results.Created($"/api/tickets/{created.Id}", created);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
    .Produces<SupportTicketDto>(StatusCodes.Status201Created)
    .Produces(StatusCodes.Status400BadRequest);

ticketsGroup.MapPatch("/{ticketId:guid}", async (
    Guid ticketId,
    UpdateTicketRequest request,
    TicketUseCases useCases,
    CancellationToken ct) =>
{
    var updated = await useCases.UpdateTicketAsync(ticketId, request, ct);
    return updated is null ? Results.NotFound() : Results.Ok(updated);
})
    .Produces<SupportTicketDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

ticketsGroup.MapPost("/{ticketId:guid}/resolve", async (
    Guid ticketId,
    ResolveTicketRequest request,
    TicketUseCases useCases,
    CancellationToken ct) =>
{
    try
    {
        var resolved = await useCases.ResolveTicketAsync(ticketId, request, ct);
        return resolved is null ? Results.NotFound() : Results.Ok(resolved);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
    .Produces<SupportTicketDto>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status404NotFound);

ticketsGroup.MapGet("/{ticketId:guid}/photos", async (
    Guid ticketId,
    TicketUseCases useCases,
    CancellationToken ct) =>
    Results.Ok(await useCases.ListTicketPhotosAsync(ticketId, ct)))
    .Produces<IReadOnlyList<TicketPhotoDto>>(StatusCodes.Status200OK);

ticketsGroup.MapPost("/{ticketId:guid}/photos", async (
    Guid ticketId,
    HttpRequest httpRequest,
    ClaimsPrincipal principal,
    TicketUseCases useCases,
    CancellationToken ct) =>
{
    if (!httpRequest.HasFormContentType)
    {
        return Results.BadRequest(new { message = "Se requiere multipart/form-data para subir fotos." });
    }

    var form = await httpRequest.ReadFormAsync(ct);
    var file = form.Files.GetFile("file") ?? form.Files.FirstOrDefault();
    if (file is null)
    {
        return Results.BadRequest(new { message = "Debes adjuntar una imagen." });
    }

    var note = form["note"].ToString();
    var rawStage = form["stage"].ToString();
    var stage = Enum.TryParse<TicketPhotoStage>(rawStage, true, out var parsedStage)
        ? parsedStage
        : TicketPhotoStage.Evidencia;
    var subClaim = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
    Guid? uploadedByUserId = Guid.TryParse(subClaim, out var parsedUser) ? parsedUser : null;

    await using var stream = file.OpenReadStream();
    var outcome = await useCases.UploadTicketPhotoAsync(
        ticketId,
        stage,
        note,
        file.FileName,
        file.ContentType,
        file.Length,
        stream,
        uploadedByUserId,
        ct);

    if (outcome.NotFound)
    {
        return Results.NotFound();
    }

    if (!outcome.Success)
    {
        return Results.BadRequest(new { message = outcome.ErrorMessage });
    }

    return Results.Created($"/api/tickets/photos/{outcome.Photo!.Id}", outcome.Photo);
})
    .DisableAntiforgery()
    .Produces<TicketPhotoDto>(StatusCodes.Status201Created)
    .Produces(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status404NotFound);

ticketsGroup.MapGet("/photos/{photoId:guid}", async (
    Guid photoId,
    TicketUseCases useCases,
    CancellationToken ct) =>
{
    var result = await useCases.OpenTicketPhotoStreamAsync(photoId, ct);
    return result is null
        ? Results.NotFound()
        : Results.File(result.Stream, result.ContentType, enableRangeProcessing: true);
})
    .Produces(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

ticketsGroup.MapDelete("/photos/{photoId:guid}", async (
    Guid photoId,
    TicketUseCases useCases,
    CancellationToken ct) =>
{
    var deleted = await useCases.DeleteTicketPhotoAsync(photoId, ct);
    return deleted ? Results.NoContent() : Results.NotFound();
})
    .Produces(StatusCodes.Status204NoContent)
    .Produces(StatusCodes.Status404NotFound);

app.Run();
