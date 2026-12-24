# Stage 1: Restore and build .NET 10 backend
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and central build/package manifests first for layer caching.
COPY backend/Directory.Build.props backend/Directory.Packages.props backend/KubePilot.sln backend/
COPY backend/src/KubePilot.Domain/KubePilot.Domain.csproj backend/src/KubePilot.Domain/
COPY backend/src/KubePilot.Application/KubePilot.Application.csproj backend/src/KubePilot.Application/
COPY backend/src/KubePilot.Infrastructure/KubePilot.Infrastructure.csproj backend/src/KubePilot.Infrastructure/
COPY backend/src/KubePilot.Api/KubePilot.Api.csproj backend/src/KubePilot.Api/
COPY backend/tests/KubePilot.UnitTests/KubePilot.UnitTests.csproj backend/tests/KubePilot.UnitTests/
COPY backend/tests/KubePilot.IntegrationTests/KubePilot.IntegrationTests.csproj backend/tests/KubePilot.IntegrationTests/

RUN dotnet restore backend/src/KubePilot.Api/KubePilot.Api.csproj

# Copy source and publish API.
COPY backend/src backend/src
RUN dotnet publish backend/src/KubePilot.Api/KubePilot.Api.csproj \
    --configuration Release \
    --no-restore \
    -o /app/publish \
    /p:UseAppHost=false

# Stage 2: Minimal runtime image running as non-root user
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Install curl strictly for Docker Compose health checks (minimal, no recommends).
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_EnableDiagnostics=0

COPY --from=build --chown=app:app /app/publish ./

USER app
EXPOSE 8080

ENTRYPOINT ["dotnet", "KubePilot.Api.dll"]
