# Stage 1: Restore and build .NET 10 backend
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and central build/package manifests first for layer caching.
COPY backend/Directory.Build.props backend/Directory.Packages.props backend/QPilot.sln backend/
COPY backend/src/QPilot.Domain/QPilot.Domain.csproj backend/src/QPilot.Domain/
COPY backend/src/QPilot.Application/QPilot.Application.csproj backend/src/QPilot.Application/
COPY backend/src/QPilot.Infrastructure/QPilot.Infrastructure.csproj backend/src/QPilot.Infrastructure/
COPY backend/src/QPilot.Api/QPilot.Api.csproj backend/src/QPilot.Api/
COPY backend/tests/QPilot.UnitTests/QPilot.UnitTests.csproj backend/tests/QPilot.UnitTests/
COPY backend/tests/QPilot.IntegrationTests/QPilot.IntegrationTests.csproj backend/tests/QPilot.IntegrationTests/

RUN dotnet restore backend/src/QPilot.Api/QPilot.Api.csproj

# Copy source and publish API.
COPY backend/src backend/src
RUN dotnet publish backend/src/QPilot.Api/QPilot.Api.csproj \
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

ENTRYPOINT ["dotnet", "QPilot.Api.dll"]
