# Reglas del Backend — ASP.NET Core (.NET 8/9)

Estas reglas complementan las reglas globales en [../AGENTS.md](../AGENTS.md).

## 1. Estilo de Código

- **PROHIBIDO escribir comentarios en el código** (`//`, `/* */`, `///` XML comments). Todo el código debe ser autoexplicativo a través de nombres de dominio claros, tipos fuertes y métodos cortos con responsabilidad única.
- Usar C# moderno (records, primary constructors cuando mejoren legibilidad, pattern matching, `CancellationToken` en toda operación asíncrona).
- Evitar lógica de negocio en endpoints/controllers; delegar siempre a casos de uso en `Application`.

## 2. Swagger / OpenAPI (Obligatorio)

- Configurar y mantener **Swagger / OpenAPI** activo en el proyecto `VisorFtth.Api`.
- Todos los endpoints deben declarar explícitamente sus tipos de respuesta (`Produces<T>`, `ProducesProblem`, códigos HTTP exactos), tags por dominio de negocio y esquema de autenticación Bearer JWT en Swagger UI.
- El contrato OpenAPI generado debe ser lo suficientemente preciso como para documentar y consumir la API desde el frontend sin ambigüedades.

## 3. Clean Architecture + Screaming Architecture

Mantener estrictamente la separación de capas y el agrupamiento por dominio de negocio FTTH:

```text
src/
├── Core/
│   ├── VisorFtth.Domain/
│   │   ├── Tenants/
│   │   ├── PlantaExterna/
│   │   ├── RedOptica/
│   │   └── Monitoreo/
│   └── VisorFtth.Application/
│       ├── Common/
│       ├── Factibilidad/
│       ├── PlantaExterna/
│       ├── SincronizacionSmartOlt/
│       ├── MonitoreoCaidas/
│       └── AdministracionTenants/
├── Infrastructure/
│   └── VisorFtth.Infrastructure/
│       ├── Persistence/
│       ├── MultiTenancy/
│       ├── SmartOlt/
│       ├── Notifications/
│       └── BackgroundWorkers/
└── Presentation/
    └── VisorFtth.Api/
        ├── Endpoints/
        ├── Middlewares/
        └── Extensions/
```

- `VisorFtth.Domain`: entidades, Value Objects (`Coordenada`, `PotenciaOptica`), enums (`CausaCaida`) y reglas puras. Cero dependencias de EF Core, ASP.NET o librerías externas.
- `VisorFtth.Application`: casos de uso (commands/queries/handlers), DTOs e interfaces de puertos (`ISmartOltGateway`, `ISmartOltEventStream`, `ITenantContext`, `IEncryptionService`, `ITelegramNotifier`).
- `VisorFtth.Infrastructure`: EF Core + PostgreSQL/PostGIS, Global Query Filters por `tenant_id`, cifrado AES-256 de API keys, cliente HTTP/SSE resiliente con Polly hacia SmartOLT, Telegram Bot API y `BackgroundService`.
- `VisorFtth.Api`: Minimal APIs o endpoints agrupados por dominio FTTH, autenticación JWT, middlewares y Swagger.

## 4. Integración SmartOLT y Persistencia

- **Solo lectura (`GET`):** `ISmartOltGateway` solo expone operaciones de lectura. Autenticación mediante header `X-Token`.
- **Resiliencia:** manejar con Polly el límite de 1,000 req/h y 15 req/s, respetar `HTTP 429` + `Retry-After`, monitorear `X-RateLimit-*` y añadir jitter aleatorio en tareas periódicas.
- **OLTs vencidas:** tolerar `subscription_expired: true`, `expired_olts` y `HTTP 403 (forbidden)` por `olt_id` sin abortar el resto del tenant.
- **Reconciliación de datos:** tolerar `odb_port`, `latitude` y `longitude` nulos o vacíos; cruzar ONUs y NAPs por `odb_id` y `odb_name`; mantener `CapacidadPuertos` (8/16) como atributo propio en PostGIS.
- **PostGIS y Multi-Tenancy:** toda tabla operativa lleva `tenant_id` indexado y filtro global obligatorio en `DbContext`.
