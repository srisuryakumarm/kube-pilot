# Kubernetes Development Manifests

These manifests prepare the isolated `kube-pilot-dev` namespace and namespace-scoped least-privilege RBAC for KubePilot development deployments.

> **Important:** Verify your active Kubernetes context points to the intended local development cluster before applying manifests.

```bash
kubectl config current-context
kubectl apply -f deploy/kubernetes/namespace.yaml
kubectl apply -f deploy/kubernetes/rbac.yaml
```

## Verify Namespace and RBAC

```bash
kubectl get namespace kube-pilot-dev
kubectl get serviceaccount,role,rolebinding -n kube-pilot-dev
```

## Inspect Workloads Deployed by KubePilot

```bash
kubectl get deployments -n kube-pilot-dev
kubectl get services -n kube-pilot-dev
kubectl get pods -n kube-pilot-dev
```

## Port-Forward a Deployed Sample Application

Replace `<service-name>` and `<port>` with the deployed Service details (for example, `nginx-demo` on port `80`):

```bash
kubectl port-forward -n kube-pilot-dev svc/<service-name> 8081:<port>
```

Then browse to `http://127.0.0.1:8081`.

## Security Notes

- KubePilot restricts deployments to configured allowed namespaces (`kube-pilot-dev` by default).
- It refuses to deploy to `default`, `kube-system`, `kube-public`, or `kube-node-lease`.
- No `ClusterRole`, `LoadBalancer`, or `Ingress` resources are created in Phase 1.
- Never commit kubeconfig files, client certificates, or bearer tokens.
