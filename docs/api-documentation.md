# KubePilot REST API Documentation

Base URL (local development): `http://localhost:5080`

Interactive OpenAPI / Swagger UI (Development environment only):

- Swagger UI: `http://localhost:5080/swagger`
- OpenAPI JSON: `http://localhost:5080/openapi/v1.json`

All error responses follow **RFC 7807 Problem Details** (`application/problem+json`) with a `traceId` field.

---

## Health

### `GET /api/health/live`

Liveness check confirming `KubePilot.Api` is running.

- `200 OK`: `{ "status": "Healthy", "service": "KubePilot.Api", "timestamp": "..." }`

### `GET /api/health/ready`

Readiness check verifying PostgreSQL connectivity and that `pilot.schema_migrations` contains applied migrations.

- `200 OK`: `{ "status": "Ready", "database": "Healthy", "message": "PostgreSQL ready (2 migration(s) applied in pilot schema).", "timestamp": "..." }`
- `503 Service Unavailable`: Database unreachable or migrations missing.

---

## Dashboard

### `GET /api/dashboard`

Returns live aggregate metrics from `pilot.fn_get_dashboard_summary()`, cluster health overview, application status overview, and the 10 most recent deployments.

- `200 OK`: `DashboardDto`

---

## Clusters

### `GET /api/clusters`

Lists all registered clusters ordered by name (`ClusterDto[]`).

### `GET /api/clusters/contexts`

Lists safe context metadata discovered from kubeconfig (`contextName`, `apiServerEndpoint`, `isCurrentContext`, `alreadyRegistered`). Never returns certificates, keys, or tokens.

### `GET /api/clusters/{id}`

Returns a single cluster (`ClusterDto`). Returns `404 Not Found` if missing.

### `POST /api/clusters`

Registers an eligible cluster context and immediately runs a connectivity check against its target namespace.

Request body (`CreateClusterRequest`):

```json
{
  "name": "Docker Desktop Local",
  "contextName": "docker-desktop",
  "defaultNamespace": "kube-pilot-dev"
}
```

Validation rules:

- `name`: required, max 150 characters, unique.
- `contextName`: required, max 200 characters, unique.
- `defaultNamespace`: optional (defaults to `kube-pilot-dev`), valid DNS-1123 label, reserved namespaces blocked, must be in `Kubernetes:AllowedNamespaces`.

Responses: `201 Created`, `400 Bad Request`, `403 Forbidden`, `409 Conflict`.

### `PUT /api/clusters/{id}`

Updates cluster display name, context name, and target namespace (`UpdateClusterRequest`).

Responses: `200 OK`, `400 Bad Request`, `403 Forbidden`, `404 Not Found`, `409 Conflict`.

### `GET /api/clusters/{id}/health`

Executes a live Kubernetes `/version` and target namespace check, persists the updated status/version/`lastHealthCheckAt`, records an audit event, and returns `ClusterHealthResultDto`.

Responses: `200 OK`, `404 Not Found`.

---

## Applications

### `GET /api/applications`

Lists all managed applications (`ApplicationDto[]`).

### `GET /api/applications/{id}`

Returns application details including its deployment history (`ApplicationDetailDto`). Returns `404 Not Found` if missing.

### `POST /api/applications`

Creates an application definition mapped to a registered cluster and allowed namespace.

Request body (`CreateApplicationRequest`):

```json
{
  "name": "nginx-demo",
  "description": "Sample web application for Phase 1 verification",
  "repositoryUrl": "https://github.com/srisuryakumarm/kube-pilot",
  "containerImage": "nginx",
  "defaultImageTag": "alpine",
  "containerPort": 80,
  "clusterId": "<cluster-uuid>",
  "namespace": "kube-pilot-dev"
}
```

Validation rules:

- `name`: required, max 150 characters, unique per `(clusterId, namespace, name)`.
- `containerImage`: required, max 500 chars, no whitespace.
- `defaultImageTag`: required, max 128 chars, no whitespace.
- `containerPort`: integer between `1` and `65535`.
- `repositoryUrl`: optional, valid `http://` or `https://` URL.
- `namespace`: optional (defaults to cluster's `defaultNamespace`), valid DNS-1123 label, reserved namespaces blocked, must be in `Kubernetes:AllowedNamespaces`.

Responses: `201 Created`, `400 Bad Request`, `403 Forbidden`, `404 Not Found`, `409 Conflict`.

### `PUT /api/applications/{id}`

Updates an application definition (`UpdateApplicationRequest`).

Responses: `200 OK`, `400 Bad Request`, `403 Forbidden`, `404 Not Found`, `409 Conflict`.

---

## Deployments

### `GET /api/deployments`

Lists deployment history ordered newest first.

Optional query parameters:

- `applicationId` (UUID)
- `clusterId` (UUID)
- `limit` (integer, clamped to `1..200`, default `50`)

### `GET /api/deployments/{id}`

Returns full details for a single deployment (`DeploymentDto`). Returns `404 Not Found` if missing.

### `POST /api/deployments`

Initiates an **actual Kubernetes deployment** (`apps/v1` `Deployment` + `v1` `ClusterIP` `Service`), waits for pod readiness up to `timeoutSeconds`, persists the final status (`Succeeded`, `Failed`, or `TimedOut`), updates application status, and writes audit events.

Request body (`CreateDeploymentRequest`):

```json
{
  "applicationId": "<application-uuid>",
  "clusterId": "<cluster-uuid>",
  "imageRepository": "nginx",
  "version": "alpine",
  "replicas": 1,
  "timeoutSeconds": 120
}
```

Validation rules:

- `applicationId` / `clusterId`: required, must exist.
- `imageRepository`: optional (defaults to application's `containerImage`), no whitespace.
- `version`: required, max 128 chars, no whitespace.
- `replicas`: optional (default `1`), integer `1..10`.
- `timeoutSeconds`: optional (default `120`), integer `10..600`.
- Target namespace must not be reserved and must be inside `Kubernetes:AllowedNamespaces`.

Responses: `201 Created` (returns persisted `DeploymentDto`, including `Failed` or `TimedOut` outcome and `errorMessage`), `400 Bad Request`, `403 Forbidden`, `404 Not Found`.

---

## Record Deletion Policy

Permanent record deletion endpoints are intentionally omitted in Phase 1 to preserve deployment and audit history.
