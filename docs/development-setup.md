# Development Setup Guide

## Selected Technology Versions

| Component | Version | Notes |
| --- | --- | --- |
| .NET SDK / Runtime | `10.0.100` (`net10.0` LTS) | Latest supported .NET LTS release; C# 14 |
| EF Core / Npgsql | `10.0.16` / `10.0.4` | Official Npgsql EF Core 10 provider |
| KubernetesClient | `21.0.41` | Official C# Kubernetes client (`YamlDotNet` pinned to `18.1.2`) |
| Angular / CLI | `22.3.x` / `22.3.2` | Latest stable Angular compatible with Node.js 24 |
| Node.js / npm | `v24.15.0` / `11.12.1` | Supported LTS runtime for Angular 22 |
| TypeScript / Vitest | `6.0.2` / `5.1.2` | Strict TS + built-in Angular Vitest unit-test runner |
| PostgreSQL | `18-alpine` (`18.7`) | Matches local Homebrew `psql 18.7` CLI |
| Docker / Compose | `29.10.2` / `v5.8.1` | Docker Desktop arm64 |
| Kubernetes | `v1.36.1` | Existing Docker Desktop cluster (`docker-desktop` context) |
| PowerShell | `7.5.4` | Used to validate `.ps1` generator and apply scripts |

## Port Allocation (macOS Safe Defaults)

| Service | Host Port | Reason |
| --- | --- | --- |
| PostgreSQL (Docker) | `127.0.0.1:5433` | Avoids collision with local Homebrew PostgreSQL on `5432` |
| Backend API (`KubePilot.Api`) | `127.0.0.1:5080` | Avoids collision with macOS AirPlay Receiver on `5000` |
| Frontend (`ng serve` / Nginx) | `127.0.0.1:4200` | Standard Angular dev port |

All ports are configurable in `.env`.

## Local Environment Bootstrapping

1. Copy `.env.example` to `.env` and replace placeholder passwords:

   ```bash
   cp .env.example .env
   ```

2. Start PostgreSQL:

   ```bash
   docker compose up -d postgres
   ```

3. Verify and apply database schema scripts:

   ```bash
   ./generate-db-script.sh --check
   ./scripts/apply-db-script.sh
   ```

4. Prepare the Kubernetes namespace and least-privilege RBAC (confirm context first):

   ```bash
   kubectl config current-context
   kubectl apply -f deploy/kubernetes/namespace.yaml
   kubectl apply -f deploy/kubernetes/rbac.yaml
   ```

5. Start the backend on the host (recommended for Docker Desktop Kubernetes connectivity):

   ```bash
   APP_USER="$(grep '^POSTGRES_APP_USER=' .env | cut -d= -f2-)"
   APP_PASS="$(grep '^POSTGRES_APP_PASSWORD=' .env | cut -d= -f2-)"
   PG_PORT="$(grep '^POSTGRES_PORT=' .env | cut -d= -f2-)"
   PG_DB="$(grep '^POSTGRES_DB=' .env | cut -d= -f2-)"

   ASPNETCORE_ENVIRONMENT=Development \
   ASPNETCORE_URLS=http://localhost:5080 \
   ConnectionStrings__KubePilotDatabase="Host=127.0.0.1;Port=${PG_PORT};Database=${PG_DB};Username=${APP_USER};Password=${APP_PASS};Search Path=pilot" \
   dotnet run --project backend/src/KubePilot.Api/KubePilot.Api.csproj --no-launch-profile
   ```

6. Start the Angular frontend:

   ```bash
   cd frontend
   npm ci
   npm start -- --port 4200 --host 127.0.0.1
   ```

7. Open `http://127.0.0.1:4200`.

## Running the Full Stack via Docker Compose

```bash
docker compose build
docker compose up -d
```

See [kubernetes-integration.md](kubernetes-integration.md) for why host execution is recommended when deploying to Docker Desktop Kubernetes (`https://127.0.0.1:6443`).
