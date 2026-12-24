using System.Net;
using k8s;
using k8s.Autorest;
using Microsoft.Extensions.Logging;
using KubePilot.Application.Interfaces;
using KubePilot.Domain.Enums;

namespace KubePilot.Infrastructure.Kubernetes;

public sealed class KubernetesHealthService(
    IKubernetesClientFactory clientFactory,
    IKubernetesClusterService clusterService,
    ILogger<KubernetesHealthService> logger) : IKubernetesHealthService
{
    public async Task<KubernetesClusterHealth> CheckConnectivityAsync(
        string contextName,
        string targetNamespace,
        CancellationToken cancellationToken)
    {
        var contextInfo = clusterService.FindContext(contextName);
        var endpoint = contextInfo?.ApiServerEndpoint;

        try
        {
            using var client = clientFactory.CreateClient(contextName);
            var version = await client.Version.GetCodeAsync(cancellationToken);
            var gitVersion = version?.GitVersion;

            var namespaceExists = false;
            try
            {
                await client.CoreV1.ReadNamespaceAsync(targetNamespace, cancellationToken: cancellationToken);
                namespaceExists = true;
            }
            catch (HttpOperationException ex) when (ex.Response.StatusCode == HttpStatusCode.NotFound)
            {
                namespaceExists = false;
            }
            catch (HttpOperationException ex) when (ex.Response.StatusCode == HttpStatusCode.Forbidden)
            {
                logger.LogWarning("Namespace {Namespace} returned 403 for context {ContextName}", targetNamespace, contextName);
                return new KubernetesClusterHealth(
                    IsReachable: true,
                    NamespaceExists: false,
                    Status: ClusterStatus.Degraded,
                    KubernetesVersion: gitVersion,
                    ApiServerEndpoint: endpoint,
                    Message: $"Cluster reachable ({gitVersion}), but access to namespace '{targetNamespace}' is forbidden by RBAC.");
            }

            if (namespaceExists)
            {
                return new KubernetesClusterHealth(
                    IsReachable: true,
                    NamespaceExists: true,
                    Status: ClusterStatus.Connected,
                    KubernetesVersion: gitVersion,
                    ApiServerEndpoint: endpoint,
                    Message: $"Connected to cluster ({gitVersion}); namespace '{targetNamespace}' is ready.");
            }

            return new KubernetesClusterHealth(
                IsReachable: true,
                NamespaceExists: false,
                Status: ClusterStatus.Degraded,
                KubernetesVersion: gitVersion,
                ApiServerEndpoint: endpoint,
                Message: $"Cluster reachable ({gitVersion}), but namespace '{targetNamespace}' does not exist. Apply deploy/kubernetes/namespace.yaml.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Health check failed for Kubernetes context {ContextName}", contextName);
            return new KubernetesClusterHealth(
                IsReachable: false,
                NamespaceExists: false,
                Status: ClusterStatus.Disconnected,
                KubernetesVersion: null,
                ApiServerEndpoint: endpoint,
                Message: $"Unable to reach Kubernetes cluster context '{contextName}': {ex.Message}");
        }
    }
}
