# Kubernetes Development Manifests

These manifests prepare the isolated `qpilot-dev` namespace and namespace-scoped least-privilege RBAC for KubePilot development deployments.

> **Important:** Verify your active Kubernetes context points to the intended local development cluster before applying manifests.

```bash
kubectl config current-context
kubectl apply -f deploy/kubernetes/namespace.yaml
kubectl apply -f deploy/kubernetes/rbac.yaml
```

## Verify Namespace and RBAC

```bash
kubectl get namespace qpilot-dev
kubectl get serviceaccount,role,rolebinding -n qpilot-dev
```

## Inspect Workloads Deployed by KubePilot

```bash
kubectl get deployments -n qpilot-dev
kubectl get services -n qpilot-dev
kubectl get pods -n qpilot-dev
```

## Port-Forward a Deployed Sample Application

Replace `<service-name>` and `<port>` with the deployed Service details (for example, `nginx-demo` on port `80`):

```bash
kubectl port-forward -n qpilot-dev svc/<service-name> 8081:<port>
```

Then browse to `http://127.0.0.1:8081`.

## Security Notes

- KubePilot restricts deployments to configured allowed namespaces (`qpilot-dev` by default).
- It refuses to deploy to `default`, `kube-system`, `kube-public`, or `kube-node-lease`.
- No `ClusterRole`, `LoadBalancer`, or `Ingress` resources are created in Phase 1.
- Never commit kubeconfig files, client certificates, or bearer tokens.
