# KubePilot Development Roadmap

This roadmap outlines KubePilot's staged evolution. **Phase 1 — Foundation** is implemented in this repository; Phases 2–6 describe planned future work.

---

## Phase 1 — Foundation *(Completed)*

- **Objectives**: Establish a clean monorepo, working full-stack application, canonical PostgreSQL schema with deterministic script generation, real Kubernetes deployment workflow, automated tests, Docker packaging, and documentation.
- **Major Features**: Dashboard powered by live API/DB data, Cluster registration & health checks, Application CRUD, real Kubernetes `Deployment` + `ClusterIP` `Service` rollout, audit trail, namespace isolation (`kube-pilot-dev`).
- **Deliverables**: `frontend/` (Angular 22), `backend/` (.NET 10 `KubePilot.sln`), `db-scripts/` + `scripts.sql` + Bash/PowerShell generators, `deploy/kubernetes/`, Dockerfiles, `docker-compose.yml`, CI workflow, unit & Testcontainers integration tests, documentation.
- **Dependencies**: Docker Desktop, Kubernetes cluster, .NET 10 SDK, Node.js 24.
- **Technical Considerations**: Single schema authority (SQL scripts), no stored kubeconfig credentials, least-privilege DB and K8s RBAC.
- **Completion Criteria**: Production builds pass, automated tests pass, `scripts.sql` is deterministic and idempotent, and at least one real workload deploys end-to-end through the UI.

---

## Phase 2 — Cluster Management

- **Objectives**: Expand multi-cluster visibility, diagnostics, and connection lifecycle management.
- **Major Features**: Multi-cluster registration across remote/kind/minikube/cloud clusters, node & namespace resource diagnostics, RBAC permission self-checks (`SelfSubjectAccessReview`), scheduled background connectivity polling, cluster labels/environments (dev/staging/prod).
- **Deliverables**: Diagnostics API endpoints, background worker service, cluster capacity & event views, encrypted external secret-store references (Vault / Cloud Secret Manager) for non-host clusters.
- **Dependencies**: Phase 1 `IKubernetesClusterService` and `Cluster` domain model.
- **Technical Considerations**: Keep credentials outside PostgreSQL; isolate connectivity failures per cluster with circuit breakers/timeouts.
- **Completion Criteria**: Multiple heterogeneous clusters monitored concurrently with clear permission diagnostics and zero credential leakage.

---

## Phase 3 — Advanced Deployment Management

- **Objectives**: Support production-grade release strategies, templating, configuration, and safe recovery.
- **Major Features**: Helm chart deployment & value overrides, environment-scoped ConfigMap/Secret references, rolling/canary/blue-green strategies, revision history inspection, one-click rollback, manual scaling, deployment cancellation.
- **Deliverables**: `IHelmReleaseService`, environment entity & migrations, release revision tracking table, rollback & diff UI views, deployment strategy configuration forms.
- **Dependencies**: Phase 2 multi-cluster diagnostics.
- **Technical Considerations**: Validate Helm templates safely before apply; prevent secret values from appearing in API logs or audit descriptions.
- **Completion Criteria**: Helm-backed and manifest-backed deployments support reproducible upgrades, rollbacks, and environment-specific configuration.

---

## Phase 4 — Monitoring and Observability

- **Objectives**: Give operators real-time visibility into running workloads without leaving KubePilot.
- **Major Features**: Live pod logs streaming (SSE/SignalR), Kubernetes Events feed, historical deployment success/duration metrics, OpenTelemetry tracing, Prometheus metrics scraping, alerting rules (Slack/webhook/email).
- **Deliverables**: Log streaming hub, metrics ingestion/integration adapter, health history time-series schema, alerting engine, observability dashboards.
- **Dependencies**: Phase 3 deployment revision metadata.
- **Technical Considerations**: Bound log buffer sizes and stream timeouts; redact secrets from logs; apply retention policies.
- **Completion Criteria**: Operators can diagnose failing pods using logs, events, and historical trends directly in KubePilot.

---

## Phase 5 — Release and CI/CD

- **Objectives**: Automate release pipelines and connect source control to controlled environment promotion.
- **Major Features**: GitHub webhook integration, container registry tag discovery, release promotion pipelines (`dev` -> `staging` -> `prod`), manual approval gates, release notes generation, scheduled deployment windows.
- **Deliverables**: Webhook receiver endpoints with HMAC verification, pipeline engine, approval workflow tables and UI, GitHub Actions reusable workflow.
- **Dependencies**: Phase 3–4 deployment and observability capabilities.
- **Technical Considerations**: Ensure webhook idempotency, replay protection, and immutable artifact digests (`@sha256:...`).
- **Completion Criteria**: Pushing a tagged image triggers an auditable promotion pipeline with optional manual approval gates.

---

## Phase 6 — Enterprise Readiness

- **Objectives**: Prepare KubePilot for multi-team production operations and compliance.
- **Major Features**: OIDC/SSO authentication (Entra ID, Keycloak, Okta), fine-grained RBAC per project/environment, multi-tenancy/workspaces, tamper-evident audit exports, rate limiting, high-availability backend deployment (stateless replicas + Postgres HA), backup/DR runbooks.
- **Deliverables**: Auth middleware & token validation, tenant/role schema migrations, official KubePilot Helm chart, security hardening checklist, load test baselines.
- **Dependencies**: Phases 1–5.
- **Technical Considerations**: Zero-trust service-to-service communication, row-level isolation or strict tenant scoping, OWASP ASVS compliance.
- **Completion Criteria**: Passes independent security review, HA failover test, and multi-tenant authorization test suite.
