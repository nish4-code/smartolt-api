FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY VisorFtth.sln ./
COPY src/Core/VisorFtth.Domain/VisorFtth.Domain.csproj src/Core/VisorFtth.Domain/
COPY src/Core/VisorFtth.Application/VisorFtth.Application.csproj src/Core/VisorFtth.Application/
COPY src/Infrastructure/VisorFtth.Infrastructure/VisorFtth.Infrastructure.csproj src/Infrastructure/VisorFtth.Infrastructure/
COPY src/Presentation/VisorFtth.Api/VisorFtth.Api.csproj src/Presentation/VisorFtth.Api/

RUN dotnet restore VisorFtth.sln

COPY src/ src/
RUN dotnet publish src/Presentation/VisorFtth.Api/VisorFtth.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN mkdir -p /var/lib/visor-ftth/uploads

COPY --from=build /app/publish ./

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:5159
ENV Storage__UploadsPath=/var/lib/visor-ftth/uploads

EXPOSE 5159

ENTRYPOINT ["dotnet", "VisorFtth.Api.dll"]
