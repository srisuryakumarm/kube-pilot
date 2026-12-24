# KubePilot

**KubePilot** is a Kubernetes deployment and release management platform built as a modular monorepo with **Angular 22**, **.NET 10 LTS**, **PostgreSQL 18**, **Docker**, and native **Kubernetes API** integration.

> **Naming conventions:** The GitHub repository and local directory are named **`kube-pilot`**. The product name is **KubePilot**. The .NET solution uses **`KubePilot.sln`**, the PostgreSQL database is **`kubepilot`**, the canonical schema is **`pilot`**, and the isolated Kubernetes development namespace is **`kube-pilot-dev`**.

---

## Key Features (Phase 1 — Foundation)

- **Live Dashboard** — Displays real-time aggregate metrics (total/connected clusters, total applications, active/failed deployments), cluster health summary, application status, and recent deployment activity straight from PostgreSQL (`pilot.fn_get_dashboard_summary()`).
- **Cluster Management** — Discovers local kubeconfig contexts (metadata only — no secrets exposed), registers eligible clusters, persists metadata without storing kubeconfig credentials, and runs live Kubernetes `/version` + namespace connectivity checks.
- **Application Management** — Typed reactive forms for defining container images, default tags, container ports, target clusters, namespaces, and repository metadata with full deployment history per application.
- **Real Kubernetes Deployments** — Initiates actual `apps/v1` `Deployment` and `v1` `ClusterIP` `Service` rollouts via `KubernetesClient`, waits for pod readiness (or fails fast on `ImagePullBackOff` / `CrashLoopBackOff` / timeout), persists final state and audit events in PostgreSQL, and displays `kubectl` inspection & port-forward commands.
- **Canonical SQL Schema & Deterministic Generators** — Single source of truth under `db-scripts/`, assembled into `scripts.sql` identically by both `generate-db-script.sh` and `generate-db-script.ps1`.
- **Automated Testing** — xUnit unit tests, **Testcontainers PostgreSQL 18** integration tests (executing `scripts.sql` twice for idempotency), and Angular **Vitest** unit tests.
- **Containerization & CI** — Multi-stage non-root Dockerfiles, localhost-bound Docker Compose stack, and GitHub Actions workflow.

---

## Architecture Summary

- **Frontend (`frontend/`)**: Angular 22.3 standalone components, Signals, `OnPush`, lazy-loaded routes, strict TypeScript & templates, typed reactive forms, RFC 7807 error interceptor, Vitest unit tests.
- **Backend (`backend/`)**: Modular monolith (`KubePilot.Domain`, `KubePilot.Application`, `KubePilot.Infrastructure`, `KubePilot.Api`), Central Package Management (`Directory.Packages.props`), `TreatWarningsAsErrors=true`, FluentValidation, Serilog, Swagger/OpenAPI (Development), `KubernetesClient` 21.0.41 (with `YamlDotNet` pinned to `18.1.2`).
- **Database (`db-scripts/` + `scripts.sql`)**: PostgreSQL 18, database `kubepilot`, dedicated `pilot` schema (zero tables in `public`), versioned immutable migrations (`V0001`, `V0002`), least-privilege runtime role `kubepilot_app`.
- **Kubernetes (`deploy/kubernetes/`)**: Isolated `kube-pilot-dev` namespace with namespace-scoped least-privilege RBAC (`Role` + `RoleBinding`).

See [docs/architecture.md](docs/architecture.md) for Mermaid diagrams and detailed design decisions.

---

## Technology Stack

| Layer | Technology | Version |
| --- | --- | --- |
| Frontend | Angular / TypeScript / Vitest | `22.3.x` / `6.0.2` / `5.1.2` |
| Runtime | Node.js / npm | `24.15.0` / `11.12.1` |
| Backend | .NET SDK / Runtime (LTS) | `10.0.100` (`net10.0`) |
| ORM | Entity Framework Core + Npgsql | `10.0.16` / `10.0.4` |
| Database | PostgreSQL (`postgres:18-alpine`) | `18.7` |
| Kubernetes SDK | `KubernetesClient` (`YamlDotNet`) | `21.0.41` (`18.1.2`) |
| Testing | xUnit / Testcontainers / Vitest | `2.9.3` / `4.17.0` / `5.1.2` |
| Containers | Docker / Docker Compose | `29.10.2` / `v5.8.1` |
| Orchestration | Kubernetes (Docker Desktop) | `v1.36.1` |

---

## Repository Structure

```text
kube-pilot/
├── frontend/                   # Angular 22 application, Dockerfile, nginx.conf
├── backend/                    # KubePilot.sln, src/*, tests/*, Dockerfile
├── db-scripts/                 # Canonical PostgreSQL SQL scripts
│   ├── 00-schema/              # pilot.schema.sql
│   ├── 10-types/               # Composite types
│   ├── 20-tables/              # Baseline table definitions
│   ├── 30-migrations/          # Versioned immutable migrations (V0001, V0002)
│   ├── 40-functions/           # Query functions (RETURNS TABLE)
│   ├── 50-procedures/          # SPC / SPU / SPD / SPS routines
│   ├── 60-indexes/             # Non-unique indexes
│   └── 70-seed/                # Seed placeholder (no fake data)
├── deploy/kubernetes/          # kube-pilot-dev namespace & least-privilege RBAC
├── docs/                       # Architecture, DB, K8s, API, setup, roadmap, screenshots
├── scripts/                    # apply-db-script.(sh|ps1) & postgres-init/
├── .github/workflows/ci.yml    # GitHub Actions CI pipeline
├── generate-db-script.sh       # Deterministic SQL generator (Bash)
├── generate-db-script.ps1      # Deterministic SQL generator (PowerShell 7+)
├── scripts.sql                 # Consolidated standalone PostgreSQL script
├── docker-compose.yml          # PostgreSQL, Backend, Frontend Compose stack
├── .env.example                # Safe environment template (no real secrets)
├── .gitignore
├── .dockerignore
└── README.md
```

---

## Prerequisites

- **Git**
- **Docker Desktop** (with Kubernetes enabled for live cluster deployments)
- **.NET 10 SDK** (`10.0.100+`)
- **Node.js 24** (`^24.15.0`) and **npm**
- **`psql` CLI** (PostgreSQL 18 client recommended)
- **`kubectl`** configured to a local development cluster (e.g., `docker-desktop`)
- Optional: **PowerShell 7+** to run `.ps1` scripts on macOS/Linux/Windows

---

## Quick Start (Recommended Local Development Mode)

Running PostgreSQL in Docker and the Backend + Frontend on the host allows `KubePilot.Api` to connect safely to Docker Desktop Kubernetes at `https://127.0.0.1:6443` using your host `~/.kube/config` without rewriting URLs or weakening TLS verification.

### 1. Configure Environment

```bash
cp .env.example .env
```

Replace the placeholder passwords (`CHANGE_ME_LOCAL_ADMIN_PASSWORD` and `CHANGE_ME_LOCAL_APP_PASSWORD`) in `.env` with strong local values. `.env` is gitignored and must never be committed.

> **Port defaults:** Docker PostgreSQL publishes on `127.0.0.1:5433` (avoiding collision with a local PostgreSQL on `5432`), and `KubePilot.Api` listens on `http://localhost:5080` (avoiding macOS AirPlay on `5000`).

### 2. Start PostgreSQL and Apply `scripts.sql`

```bash
docker compose up -d postgres
./generate-db-script.sh --check
./scripts/apply-db-script.sh
```

PowerShell 7+ equivalent:

```powershell
.\generate-db-script.ps1 -Check
.\scripts\apply-db-script.ps1
```

To regenerate `scripts.sql` after adding new SQL files under `db-scripts/`:

```bash
./generate-db-script.sh
```

### 3. Prepare the Kubernetes Namespace and RBAC

Verify your active context points to your intended local cluster before applying:

```bash
kubectl config current-context
kubectl apply -f deploy/kubernetes/namespace.yaml
kubectl apply -f deploy/kubernetes/rbac.yaml
```

### 4. Start the Backend API

```bash
APP_USER="$(grep '^POSTGRES_APP_USER=' .env | cut -d= -f2-)"
APP_PASS="$(grep '^POSTGRES_APP_PASSWORD=' .env | cut -d= -f2-)"
PG_PORT="$(grep '^POSTGRES_PORT=' .env | cut -d= -f2-)"
PG_DB="$(grep '^POSTGRES_DB=' .env | cut -d= -f2-)"

ASPNETCORE_ENVIRONMENT=Development \
ASPNETCORE_URLS=http://localhost:5080 \
ConnectionStrings__KubePilotDatabase="Host=127.0.0.1;Port=${PG_PORT};Database=${PG_DB};Username=${APP_USER};Password=${APP_PASS};Search Path=pilot" \
Kubernetes__DefaultContext=docker-desktop \
Kubernetes__DefaultNamespace=kube-pilot-dev \
dotnet run --project backend/src/KubePilot.Api/KubePilot.Api.csproj --no-launch-profile
```

API endpoints:
- Health live: `http://localhost:5080/api/health/live`
- Health ready: `http://localhost:5080/api/health/ready`
- Swagger UI (Development): `http://localhost:5080/swagger`

### 5. Start the Angular Frontend

```bash
cd frontend
npm ci
npm start -- --port 4200 --host 127.0.0.1
```

Open `http://127.0.0.1:4200/`.

---

## End-to-End Kubernetes Deployment Demo

1. Open **Clusters** -> click **Use Context** on `docker-desktop` -> click **Register & Verify Health**. Confirm status shows **Connected** and version **`v1.36.1`**.
2. Open **Applications** -> click **Create Application**:
   - Name: `nginx-demo`
   - Cluster: `Docker Desktop Local`
   - Image: `nginx`, Tag: `alpine`, Port: `80`, Namespace: `kube-pilot-dev`
3. Click **Deploy** next to `nginx-demo` -> click **Deploy to Kubernetes**.
4. Confirm status transitions to **Succeeded** with **`1/1`** ready replicas.
5. Verify directly in Kubernetes:

```bash
kubectl get deployments -n kube-pilot-dev
kubectl get services -n kube-pilot-dev
kubectl get pods -n kube-pilot-dev
kubectl port-forward -n kube-pilot-dev svc/nginx-demo 8081:80
```

Visit `http://127.0.0.1:8081` to confirm `nginx` is serving traffic.

---

## Docker Compose Full-Stack Mode

```bash
docker compose build
docker compose up -d
```

- Frontend (Nginx serving production bundle + `/api/` reverse proxy): `http://127.0.0.1:4200`
- Backend API: `http://127.0.0.1:5080`
- PostgreSQL: `127.0.0.1:5433`

> **Note:** When `KubePilot.Api` runs inside a container, a host kubeconfig pointing to `https://127.0.0.1:6443` will not reach the host's Docker Desktop Kubernetes API server. Use the host-run backend mode above for live local cluster deployments.

---

## Running Automated Tests

```bash
# 1. Verify database script generator consistency
./generate-db-script.sh --check

# 2. Backend build + unit tests + Testcontainers PostgreSQL integration tests
cd backend
dotnet restore KubePilot.sln
dotnet build KubePilot.sln --no-restore --configuration Release
dotnet test tests/KubePilot.UnitTests/KubePilot.UnitTests.csproj --no-build --configuration Release
dotnet test tests/KubePilot.IntegrationTests/KubePilot.IntegrationTests.csproj --no-build --configuration Release

# 3. Frontend production build + Vitest unit tests
cd ../frontend
npm run build -- --configuration production
npm test -- --watch=false
```

---

## Documentation

- [Architecture & Mermaid Diagrams](docs/architecture.md)
- [Database Conventions & Migration Guide](docs/database-conventions.md)
- [Kubernetes Integration Guide](docs/kubernetes-integration.md)
- [REST API Documentation](docs/api-documentation.md)
- [Development Setup & Versions](docs/development-setup.md)
- [Development Roadmap (Phases 1–6)](docs/development-roadmap.md)

## Screenshots

Genuine screenshots captured against the live KubePilot stack, PostgreSQL 18 (`kubepilot`), and Docker Desktop Kubernetes `v1.36.1` (`kube-pilot-dev`):

- [Dashboard](docs/screenshots/dashboard.png)
- [Clusters](docs/screenshots/clusters.png)
- [Applications](docs/screenshots/applications.png)
- [Deployments](docs/screenshots/deployments.png)
- [Deployment Detail](docs/screenshots/deployment-detail.png)

---

## Troubleshooting

- **Port `5432` already in use**: KubePilot defaults to `POSTGRES_PORT=5433` in `.env.example` so it coexists safely with a local PostgreSQL server.
- **Port `5000` already in use on macOS**: macOS AirPlay Receiver listens on `5000`; KubePilot defaults to `API_PORT=5080`.
- **`/api/health/ready` returns `503`**: Confirm `kubepilot-postgres` is healthy (`docker compose ps`) and run `./scripts/apply-db-script.sh` to create `pilot.schema_migrations`.
- **Cluster shows `Degraded` — namespace missing**: Run `kubectl apply -f deploy/kubernetes/namespace.yaml` and `deploy/kubernetes/rbac.yaml`.
- **`scripts.sql` check fails**: Run `./generate-db-script.sh` (or `.\generate-db-script.ps1`) after modifying files under `db-scripts/`.
