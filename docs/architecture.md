# KubePilot Architecture

This document describes the implemented Phase 1 architecture of **KubePilot** (`kube-pilot` repository).

## High-Level System Architecture

KubePilot is organized as a **monolithic repository containing a modular monolithic .NET backend**, an **Angular 22 single-page application**, a **PostgreSQL 18 database** isolated in the `pilot` schema, and **direct Kubernetes API integration** using `KubernetesClient` scoped to allowed namespaces (`kube-pilot-dev`).

```mermaid
flowchart LR
    User["Engineer / Browser"]
    FE["Angular 22 SPA<br/>(frontend · :4200)"]
    API["KubePilot.Api<br/>(.NET 10 Web API · :5080)"]
    APP["KubePilot.Application<br/>(Use Cases · DTOs · Validation)"]
    DOM["KubePilot.Domain<br/>(Entities · Rules · Enums)"]
    INF["KubePilot.Infrastructure<br/>(EF Core · Npgsql · K8s Client)"]
    PG["PostgreSQL 18<br/>(db: kubepilot · schema: pilot)"]
    K8S["Kubernetes Cluster<br/>(docker-desktop · ns: kube-pilot-dev)"]
    KCFG["Host Kubeconfig<br/>(~/.kube/config)"]

    User --> FE
    FE -->|HTTP/JSON REST| API
    API --> APP
    APP --> DOM
    API --> INF
    INF --> APP
    INF --> DOM
    INF -->|EF Core + SQL Functions| PG
    INF -->|KubernetesClient 21.x HTTPS| K8S
    KCFG -.->|Read-only context selection| INF
```

## Repository Architecture

```mermaid
flowchart TD
    Root["kube-pilot/"]
    Root --> FE["frontend/<br/>Angular 22 + Vitest + Dockerfile + nginx.conf"]
    Root --> BE["backend/<br/>KubePilot.sln + Dockerfile"]
    Root --> DB["db-scripts/<br/>00-schema · 10-types · 20-tables · 30-migrations<br/>40-functions · 50-procedures · 60-indexes · 70-seed"]
    Root --> Deploy["deploy/kubernetes/<br/>namespace.yaml · rbac.yaml"]
    Root --> Scripts["scripts/<br/>apply-db-script.(sh|ps1) · postgres-init/"]
    Root --> Gen["generate-db-script.(sh|ps1) → scripts.sql"]
    Root --> Docs["docs/<br/>Architecture · DB · K8s · API · Setup · Roadmap"]
    Root --> CI[".github/workflows/ci.yml"]

    BE --> Domain["src/KubePilot.Domain"]
    BE --> Application["src/KubePilot.Application"]
    BE --> Infrastructure["src/KubePilot.Infrastructure"]
    BE --> Api["src/KubePilot.Api"]
    BE --> UnitTests["tests/KubePilot.UnitTests"]
    BE --> IntTests["tests/KubePilot.IntegrationTests"]
```

## Backend Project Responsibilities

| Project | Responsibilities | External Dependencies |
| --- | --- | --- |
| `KubePilot.Domain` | Core entities (`Cluster`, `Application`, `Deployment`, `AuditEvent`), status enums, `KubernetesNaming` DNS-1123 and reserved-namespace rules, domain exceptions. | None (pure .NET 10). |
| `KubePilot.Application` | Use-case services (`ClusterService`, `ApplicationService`, `DeploymentService`, `DashboardService`), DTOs, FluentValidation validators, repository and Kubernetes service abstractions, `KubernetesOptions`. | `FluentValidation`, `Microsoft.Extensions.*` abstractions. |
| `KubePilot.Infrastructure` | `KubePilotDbContext` mapped strictly to `pilot`, repository implementations, `DatabaseHealthProbe`, `KubernetesClientFactory`, `KubernetesClusterService`, `KubernetesHealthService`, `KubernetesDeploymentService`. | `Npgsql.EntityFrameworkCore.PostgreSQL`, `KubernetesClient` 21.0.41. |
| `KubePilot.Api` | REST controllers, RFC 7807 `ExceptionHandlingMiddleware`, CORS policy, Serilog structured logging, Swagger/OpenAPI (Development), `HealthController`. | `Swashbuckle.AspNetCore`, `Microsoft.AspNetCore.OpenApi`, `Serilog.AspNetCore`. |

Dependency direction strictly flows inward (`Api` -> `Application` / `Infrastructure` -> `Domain`). Controllers contain no Kubernetes API logic and no raw SQL.

## Frontend Architecture

The Angular 22 frontend (`frontend/src/app/`) uses:

- **Standalone components** and **Angular Signals** with `ChangeDetectionStrategy.OnPush`.
- **Lazy-loaded routes** (`dashboard`, `clusters`, `clusters/:id`, `applications`, `applications/:id`, `deployments`, `deployments/:id`).
- **Strict TypeScript** (`strict: true`) and **strict template checking** (`strictTemplates: true`).
- **Typed reactive forms** (`NonNullableFormBuilder`) across registration, application creation, and deployment initiation.
- **Centralized HTTP layer** (`core/services/*`) and **RFC 7807 error interceptor** (`apiErrorInterceptor`).
- **Reusable UI components** (`StatusBadge`, `StatePanel`, `TimeAgoPipe`).

Every metric and record displayed on the Dashboard originates from `GET /api/dashboard` (backed by `pilot.fn_get_dashboard_summary()` and live table queries).

## Deployment Request Sequence

```mermaid
sequenceDiagram
    actor User
    participant UI as Angular Deployments UI
    participant API as DeploymentsController
    participant SVC as DeploymentService
    participant DB as PostgreSQL (pilot)
    participant K8S_SVC as KubernetesDeploymentService
    participant K8S as Kubernetes API (kube-pilot-dev)

    User->>UI: Select cluster, app, image/tag, replicas, timeout
    UI->>API: POST /api/deployments
    API->>SVC: DeployAsync(request)
    SVC->>SVC: Validate DTO & enforce allowed namespace policy
    SVC->>DB: Insert deployment (InProgress) + app (Deploying) + AuditEvent
    SVC->>K8S_SVC: DeployAsync(KubernetesDeploySpec)
    K8S_SVC->>K8S: Read namespace (verify kube-pilot-dev exists)
    K8S_SVC->>K8S: Create or replace apps/v1 Deployment
    K8S_SVC->>K8S: Create or replace v1 ClusterIP Service
    loop Poll every 2s until ready, failed, or timeout
        K8S_SVC->>K8S: Read Deployment status & Pod waiting states
    end
    K8S_SVC-->>SVC: KubernetesDeployResult (Succeeded / Failed / TimedOut)
    SVC->>DB: Update deployment & application status + AuditEvent
    SVC-->>API: DeploymentDto
    API-->>UI: 201 Created (DeploymentDto)
    UI-->>User: Render actual status, ready replicas & kubectl commands
```

## Database Architecture

- **Engine**: PostgreSQL 18 (`postgres:18-alpine` in Docker Compose).
- **Database**: `kubepilot`.
- **Canonical schema**: `pilot` (zero application tables in `public`).
- **Schema authority**: Versioned SQL scripts under `db-scripts/`, consolidated deterministically into `scripts.sql` by `generate-db-script.sh` / `generate-db-script.ps1`. EF Core migrations are intentionally disabled so there is a single source of truth.
- **Roles**: Administrative owner (`kubepilot_admin`) applies `scripts.sql`; runtime API connects using least-privilege `kubepilot_app` (CRUD on `pilot` tables, `EXECUTE` on `pilot` routines, zero `CREATE` on `public`).

## Docker Deployment Architecture

Docker Compose (`docker-compose.yml`) defines three services on the private `kubepilot-net` bridge network:

- `postgres`: `postgres:18-alpine`, persistent volume `kubepilot-pgdata` mounted at `/var/lib/postgresql` (PostgreSQL 18+ layout), published strictly on `127.0.0.1:${POSTGRES_PORT:-5433}:5432`.
- `backend`: multi-stage .NET 10 runtime image running as non-root `app` on internal port `8080`, published on `127.0.0.1:${API_PORT:-5080}:8080`.
- `frontend`: multi-stage Node 24 build -> non-root Nginx serving compiled static assets and reverse-proxying `/api/` to `http://backend:8080/api/`, published on `127.0.0.1:${FRONTEND_CONTAINER_PORT:-4200}:8080`.

> **Important Local Development Note:** Because Docker Desktop Kubernetes exposes its API server on `https://127.0.0.1:6443` on the host, the **recommended local development mode** runs PostgreSQL in Docker and executes `KubePilot.Api` + Angular on the host so the backend safely reads `~/.kube/config` without rewriting API server URLs or disabling TLS verification.

## Security Boundaries

1. **No stored kubeconfig or credentials** in PostgreSQL, Git, or API responses.
2. **Namespace guardrails** enforced in Domain, FluentValidation, Application, and Infrastructure layers (`default`, `kube-system`, `kube-public`, `kube-node-lease` blocked; allow-list restricted to `kube-pilot-dev`).
3. **Least-privilege Kubernetes RBAC** (`Role` + `RoleBinding` in `kube-pilot-dev`, no `ClusterRole`). Deployed pods set `automountServiceAccountToken: false`.
4. **Least-privilege database role** (`kubepilot_app` has no superuser, no DDL, and no `public` schema privileges).
5. **Localhost-only ports** in `docker-compose.yml`.
6. **Non-root container execution** in both `backend/Dockerfile` (`app`) and `frontend/Dockerfile` (`nginx`).
7. **RFC 7807 error responses** with `traceId`; stack traces and secrets are never exposed to clients.

## Key Design Decisions

- **.NET 10 LTS** (`net10.0`) with **Central Package Management** (`Directory.Packages.props`) and `TreatWarningsAsErrors=true`.
- **Transitive security pin** on `YamlDotNet 18.1.2` to resolve `GHSA-r5w3-c3gf-w53h` from `KubernetesClient 21.0.41`.
- **Angular 22.3** with **Vitest 5** (matching Node.js 24.15) and zero competing UI component libraries.
- **SQL scripts as canonical schema authority** with cross-platform deterministic Bash and PowerShell generators producing byte-for-byte identical `scripts.sql`.
- **TCP socket probes** for deployed workloads so readiness/liveness work reliably for any TCP container image, not only root HTTP endpoints.
