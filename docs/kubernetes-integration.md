# Kubernetes Integration Guide

KubePilot connects to real Kubernetes clusters via the official **`KubernetesClient` (`21.0.41`)** .NET SDK — never by shelling out to `kubectl` inside backend request handlers.

---

## 1. Inspected Local Cluster

During Phase 1 environment verification on macOS arm64:

| Property | Observed Value |
| --- | --- |
| Context | `docker-desktop` |
| Distribution | Docker Desktop Kubernetes |
| API Server | `https://127.0.0.1:6443` |
| Server Version | `v1.36.1` |
| `kubectl` Client Version | `v1.36.1` |
| Node | `docker-desktop` (`Ready`, `control-plane`, `docker://29.10.2`) |
| Default StorageClass | `hostpath` (`docker.io/hostpath`) |
| KubePilot Namespace | `kube-pilot-dev` |

Verify your active cluster with read-only commands before applying manifests:

```bash
kubectl version
kubectl config get-contexts
kubectl config current-context
kubectl cluster-info
kubectl get nodes -o wide
kubectl get namespaces
kubectl get storageclass
```

---

## 2. Connectivity Architecture

`KubePilot.Infrastructure.Kubernetes` exposes three focused services behind Application-layer interfaces:

- `IKubernetesClusterService` (`KubernetesClusterService`): reads safe context metadata (`ContextName`, `ApiServerEndpoint`, `IsCurrentContext`) from kubeconfig. **Never exposes certificates, private keys, or bearer tokens.**
- `IKubernetesHealthService` (`KubernetesHealthService`): queries `/version` and verifies target namespace existence (`Connected`, `Degraded`, or `Disconnected`).
- `IKubernetesDeploymentService` (`KubernetesDeploymentService`): performs namespace-guarded create/update of `apps/v1` `Deployment` and `v1` `ClusterIP` `Service`, then polls readiness and inspects pod container waiting states (`ImagePullBackOff`, `ErrImagePull`, `CrashLoopBackOff`, etc.).

### Context & Kubeconfig Safety

- `KubernetesClientFactory` builds an isolated client configuration for the **explicitly requested context** via `KubernetesClientConfiguration.BuildConfigFromConfigObject(kubeConfig, currentContext: contextName)`.
- KubePilot **never changes** your global active `kubectl` context.
- Kubeconfig contents and credentials are **never stored** in PostgreSQL or committed to Git.
- In-cluster configuration is supported via `Kubernetes:UseInClusterConfig=true` for future in-cluster deployment.

### Host Execution vs. Backend-in-Docker

Docker Desktop's Kubernetes kubeconfig points to `https://127.0.0.1:6443`. Inside a Linux container, `127.0.0.1` refers to the container itself — not the host API server.

KubePilot intentionally does **not** rewrite kubeconfig endpoints or disable TLS verification inside Docker. Instead:

- **Recommended local mode for Kubernetes deployments**: Run PostgreSQL in Docker Compose, and run `KubePilot.Api` + Angular on the host.
- **Full Compose mode** (`docker compose up`): Runs PostgreSQL, Backend, and Frontend together for UI/API/DB checks; live host-cluster deployments require either host-run backend or a cluster-accessible kubeconfig / in-cluster deployment.

---

## 3. Namespace Isolation and RBAC

KubePilot strictly restricts deployments to configured allowed namespaces (`kube-pilot-dev` by default). It explicitly rejects:

- `default`
- `kube-system`
- `kube-public`
- `kube-node-lease`
- Any namespace not listed in `Kubernetes:AllowedNamespaces`

Apply the isolated namespace and namespace-scoped RBAC manifests:

```bash
kubectl apply -f deploy/kubernetes/namespace.yaml
kubectl apply -f deploy/kubernetes/rbac.yaml
```

`deploy/kubernetes/rbac.yaml` creates:

- `ServiceAccount/kube-pilot-deployer` in `kube-pilot-dev`
- `Role/kube-pilot-deployer-role` (least-privilege verbs on `deployments`, `replicasets`, `services`, `pods`, `events` in `kube-pilot-dev` only)
- `RoleBinding/kube-pilot-deployer-binding`

No `ClusterRole` or cluster-wide admin rights are created.

---

## 4. Real Deployment Specification

When a deployment is initiated via `POST /api/deployments`, KubePilot creates or safely updates:

1. **`apps/v1` `Deployment`**
   - Labels: `app.kubernetes.io/name`, `app.kubernetes.io/managed-by: kubepilot`, `app.kubernetes.io/part-of: kubepilot`, `app.kubernetes.io/version`, `kubepilot.io/application-id`
   - `imagePullPolicy: IfNotPresent`
   - `automountServiceAccountToken: false`
   - Resource requests: `cpu: 50m`, `memory: 64Mi`
   - Resource limits: `cpu: 250m`, `memory: 256Mi`
   - Readiness probe: TCP socket on `containerPort` (`initialDelaySeconds: 2`, `periodSeconds: 5`)
   - Liveness probe: TCP socket on `containerPort` (`initialDelaySeconds: 10`, `periodSeconds: 10`)
   - Safe update: reads existing `Deployment` and preserves `ResourceVersion` and `Uid`
2. **`v1` `Service` (`ClusterIP`)**
   - Same selector labels targeting `containerPort`
   - No `LoadBalancer` or `Ingress` created in Phase 1
   - Safe update: preserves existing `ClusterIP`, `ClusterIPs`, `ResourceVersion`, and `Uid`

Deployment polling checks every 2 seconds until `observedGeneration >= generation`, `updatedReplicas >= replicas`, `readyReplicas >= replicas`, and `availableReplicas >= replicas`, OR fails fast on `ProgressDeadlineExceeded` / pod image pull or crash-loop errors, OR returns `TimedOut` after `timeoutSeconds`.

---

## 5. Inspecting Deployed Workloads

```bash
kubectl get deployments -n kube-pilot-dev
kubectl get services -n kube-pilot-dev
kubectl get pods -n kube-pilot-dev
```

### Port-Forwarding a Sample Application

For a sample workload like `nginx-demo` listening on port `80`:

```bash
kubectl port-forward -n kube-pilot-dev svc/nginx-demo 8081:80
```

Then open `http://127.0.0.1:8081`.

---

## 6. Local Container Image Availability

For public images such as `nginx:alpine`, the cluster pulls directly from Docker Hub.

If deploying custom local images in future phases:

- **Docker Desktop Kubernetes**: shares the local Docker Desktop image store (`imagePullPolicy: IfNotPresent` finds locally built images).
- **kind**: requires `kind load docker-image <image:tag>`.
- **minikube**: requires `minikube image load <image:tag>` or building inside `minikube docker-env`.
- **kubeadm / remote clusters**: requires pushing to a container registry accessible by cluster nodes.
