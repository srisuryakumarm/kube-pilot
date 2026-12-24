using System.Net;
using k8s;
using k8s.Autorest;
using k8s.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using KubePilot.Application.Interfaces;
using KubePilot.Application.Options;
using KubePilot.Domain.Enums;
using KubePilot.Domain.Exceptions;
using KubePilot.Domain.Rules;

namespace KubePilot.Infrastructure.Kubernetes;

public sealed class KubernetesDeploymentService(
    IKubernetesClientFactory clientFactory,
    IOptions<KubernetesOptions> options,
    ILogger<KubernetesDeploymentService> logger) : IKubernetesDeploymentService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    public async Task<KubernetesDeployResult> DeployAsync(
        KubernetesDeploySpec spec,
        CancellationToken cancellationToken)
    {
        if (KubernetesNaming.IsReservedNamespace(spec.Namespace))
        {
            throw new ForbiddenNamespaceException(
                $"Deployment blocked: namespace '{spec.Namespace}' is a reserved Kubernetes namespace.");
        }

        if (!options.Value.IsNamespaceAllowed(spec.Namespace))
        {
            throw new ForbiddenNamespaceException(
                $"Deployment blocked: namespace '{spec.Namespace}' is outside configured allowed namespaces.");
        }

        if (!KubernetesNaming.IsValidDnsLabel(spec.DeploymentName) || !KubernetesNaming.IsValidDnsLabel(spec.ServiceName))
        {
            throw new ArgumentException("Deployment and service names must be valid DNS-1123 labels.");
        }

        using var client = clientFactory.CreateClient(spec.ContextName);

        // Verify target namespace exists rather than creating arbitrary namespaces implicitly.
        try
        {
            await client.CoreV1.ReadNamespaceAsync(spec.Namespace, cancellationToken: cancellationToken);
        }
        catch (HttpOperationException ex) when (ex.Response.StatusCode == HttpStatusCode.NotFound)
        {
            return new KubernetesDeployResult(
                DeploymentStatus.Failed,
                0,
                spec.DeploymentName,
                null,
                null,
                $"Namespace '{spec.Namespace}' does not exist in context '{spec.ContextName}'. Apply deploy/kubernetes/namespace.yaml first.");
        }

        var selectorLabels = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["app.kubernetes.io/name"] = spec.DeploymentName,
            ["app.kubernetes.io/managed-by"] = "kubepilot"
        };

        var metadataLabels = new Dictionary<string, string>(selectorLabels, StringComparer.Ordinal)
        {
            ["app.kubernetes.io/part-of"] = "kubepilot",
            ["app.kubernetes.io/version"] = KubernetesNaming.ToDnsLabel(spec.Version, "v1"),
            ["kubepilot.io/application-id"] = spec.ApplicationId
        };

        var deploymentManifest = BuildDeployment(spec, metadataLabels, selectorLabels);
        await UpsertDeploymentAsync(client, spec.Namespace, spec.DeploymentName, deploymentManifest, cancellationToken);

        var serviceManifest = BuildClusterIpService(spec, metadataLabels, selectorLabels);
        await UpsertServiceAsync(client, spec.Namespace, spec.ServiceName, serviceManifest, cancellationToken);

        return await WaitForReadinessAsync(client, spec, cancellationToken);
    }

    private static V1Deployment BuildDeployment(
        KubernetesDeploySpec spec,
        IDictionary<string, string> metadataLabels,
        IDictionary<string, string> selectorLabels)
    {
        return new V1Deployment
        {
            ApiVersion = "apps/v1",
            Kind = "Deployment",
            Metadata = new V1ObjectMeta
            {
                Name = spec.DeploymentName,
                NamespaceProperty = spec.Namespace,
                Labels = metadataLabels,
                Annotations = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["kubepilot.io/image"] = spec.Image,
                    ["kubepilot.io/version"] = spec.Version
                }
            },
            Spec = new V1DeploymentSpec
            {
                Replicas = spec.Replicas,
                RevisionHistoryLimit = 3,
                ProgressDeadlineSeconds = Math.Clamp(spec.TimeoutSeconds, 30, 600),
                Selector = new V1LabelSelector
                {
                    MatchLabels = selectorLabels
                },
                Template = new V1PodTemplateSpec
                {
                    Metadata = new V1ObjectMeta
                    {
                        Labels = metadataLabels
                    },
                    Spec = new V1PodSpec
                    {
                        AutomountServiceAccountToken = false,
                        Containers =
                        [
                            new V1Container
                            {
                                Name = spec.DeploymentName,
                                Image = spec.Image,
                                ImagePullPolicy = "IfNotPresent",
                                Ports =
                                [
                                    new V1ContainerPort
                                    {
                                        Name = "http",
                                        ContainerPort = spec.ContainerPort,
                                        Protocol = "TCP"
                                    }
                                ],
                                Resources = new V1ResourceRequirements
                                {
                                    Requests = new Dictionary<string, ResourceQuantity>(StringComparer.Ordinal)
                                    {
                                        ["cpu"] = new ResourceQuantity("50m"),
                                        ["memory"] = new ResourceQuantity("64Mi")
                                    },
                                    Limits = new Dictionary<string, ResourceQuantity>(StringComparer.Ordinal)
                                    {
                                        ["cpu"] = new ResourceQuantity("250m"),
                                        ["memory"] = new ResourceQuantity("256Mi")
                                    }
                                },
                                ReadinessProbe = new V1Probe
                                {
                                    TcpSocket = new V1TCPSocketAction
                                    {
                                        Port = spec.ContainerPort
                                    },
                                    InitialDelaySeconds = 2,
                                    PeriodSeconds = 5,
                                    FailureThreshold = 6
                                },
                                LivenessProbe = new V1Probe
                                {
                                    TcpSocket = new V1TCPSocketAction
                                    {
                                        Port = spec.ContainerPort
                                    },
                                    InitialDelaySeconds = 10,
                                    PeriodSeconds = 10,
                                    FailureThreshold = 3
                                }
                            }
                        ]
                    }
                }
            }
        };
    }

    private static V1Service BuildClusterIpService(
        KubernetesDeploySpec spec,
        IDictionary<string, string> metadataLabels,
        IDictionary<string, string> selectorLabels)
    {
        return new V1Service
        {
            ApiVersion = "v1",
            Kind = "Service",
            Metadata = new V1ObjectMeta
            {
                Name = spec.ServiceName,
                NamespaceProperty = spec.Namespace,
                Labels = metadataLabels
            },
            Spec = new V1ServiceSpec
            {
                Type = "ClusterIP",
                Selector = selectorLabels,
                Ports =
                [
                    new V1ServicePort
                    {
                        Name = "http",
                        Port = spec.ContainerPort,
                        TargetPort = spec.ContainerPort,
                        Protocol = "TCP"
                    }
                ]
            }
        };
    }

    private async Task UpsertDeploymentAsync(
        IKubernetes client,
        string ns,
        string name,
        V1Deployment desired,
        CancellationToken cancellationToken)
    {
        try
        {
            var existing = await client.AppsV1.ReadNamespacedDeploymentAsync(name, ns, cancellationToken: cancellationToken);
            desired.Metadata.ResourceVersion = existing.Metadata.ResourceVersion;
            desired.Metadata.Uid = existing.Metadata.Uid;
            logger.LogInformation("Updating existing Kubernetes Deployment {Namespace}/{Name}", ns, name);
            await client.AppsV1.ReplaceNamespacedDeploymentAsync(desired, name, ns, cancellationToken: cancellationToken);
        }
        catch (HttpOperationException ex) when (ex.Response.StatusCode == HttpStatusCode.NotFound)
        {
            logger.LogInformation("Creating Kubernetes Deployment {Namespace}/{Name}", ns, name);
            await client.AppsV1.CreateNamespacedDeploymentAsync(desired, ns, cancellationToken: cancellationToken);
        }
    }

    private async Task UpsertServiceAsync(
        IKubernetes client,
        string ns,
        string name,
        V1Service desired,
        CancellationToken cancellationToken)
    {
        try
        {
            var existing = await client.CoreV1.ReadNamespacedServiceAsync(name, ns, cancellationToken: cancellationToken);
            // Preserve ClusterIP and ResourceVersion when updating an existing Service.
            desired.Metadata.ResourceVersion = existing.Metadata.ResourceVersion;
            desired.Metadata.Uid = existing.Metadata.Uid;
            desired.Spec.ClusterIP = existing.Spec.ClusterIP;
            desired.Spec.ClusterIPs = existing.Spec.ClusterIPs;
            logger.LogInformation("Updating existing Kubernetes Service {Namespace}/{Name}", ns, name);
            await client.CoreV1.ReplaceNamespacedServiceAsync(desired, name, ns, cancellationToken: cancellationToken);
        }
        catch (HttpOperationException ex) when (ex.Response.StatusCode == HttpStatusCode.NotFound)
        {
            logger.LogInformation("Creating Kubernetes ClusterIP Service {Namespace}/{Name}", ns, name);
            await client.CoreV1.CreateNamespacedServiceAsync(desired, ns, cancellationToken: cancellationToken);
        }
    }

    private async Task<KubernetesDeployResult> WaitForReadinessAsync(
        IKubernetes client,
        KubernetesDeploySpec spec,
        CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(spec.TimeoutSeconds);
        var lastReady = 0;

        while (DateTimeOffset.UtcNow < deadline)
        {
            var statusObj = await client.AppsV1.ReadNamespacedDeploymentStatusAsync(
                spec.DeploymentName,
                spec.Namespace,
                cancellationToken: cancellationToken);

            var status = statusObj.Status;
            var expectedGeneration = statusObj.Metadata?.Generation ?? 0;
            var observedGeneration = status?.ObservedGeneration ?? 0;
            lastReady = status?.ReadyReplicas ?? 0;
            var updated = status?.UpdatedReplicas ?? 0;
            var available = status?.AvailableReplicas ?? 0;

            if (observedGeneration >= expectedGeneration
                && updated >= spec.Replicas
                && lastReady >= spec.Replicas
                && available >= spec.Replicas)
            {
                return new KubernetesDeployResult(
                    DeploymentStatus.Succeeded,
                    lastReady,
                    spec.DeploymentName,
                    spec.ServiceName,
                    spec.ContainerPort,
                    null);
            }

            var progressingFailure = status?.Conditions?
                .FirstOrDefault(c => c.Type == "Progressing" && c.Status == "False" && c.Reason == "ProgressDeadlineExceeded");
            if (progressingFailure is not null)
            {
                return new KubernetesDeployResult(
                    DeploymentStatus.Failed,
                    lastReady,
                    spec.DeploymentName,
                    spec.ServiceName,
                    spec.ContainerPort,
                    $"Rollout failed: {progressingFailure.Message}");
            }

            var podError = await DetectPodWaitingErrorAsync(client, spec.Namespace, spec.DeploymentName, cancellationToken);
            if (!string.IsNullOrWhiteSpace(podError))
            {
                return new KubernetesDeployResult(
                    DeploymentStatus.Failed,
                    lastReady,
                    spec.DeploymentName,
                    spec.ServiceName,
                    spec.ContainerPort,
                    podError);
            }

            await Task.Delay(PollInterval, cancellationToken);
        }

        return new KubernetesDeployResult(
            DeploymentStatus.TimedOut,
            lastReady,
            spec.DeploymentName,
            spec.ServiceName,
            spec.ContainerPort,
            $"Deployment '{spec.DeploymentName}' did not reach {spec.Replicas} ready replica(s) within {spec.TimeoutSeconds} seconds (last ready: {lastReady}).");
    }

    private static async Task<string?> DetectPodWaitingErrorAsync(
        IKubernetes client,
        string ns,
        string deploymentName,
        CancellationToken cancellationToken)
    {
        var selector = $"app.kubernetes.io/name={deploymentName},app.kubernetes.io/managed-by=kubepilot";
        var pods = await client.CoreV1.ListNamespacedPodAsync(ns, labelSelector: selector, cancellationToken: cancellationToken);

        foreach (var pod in pods.Items)
        {
            foreach (var cs in pod.Status?.ContainerStatuses ?? [])
            {
                var waiting = cs.State?.Waiting;
                if (waiting is null)
                {
                    continue;
                }

                if (waiting.Reason is "ImagePullBackOff" or "ErrImagePull" or "InvalidImageName" or "CrashLoopBackOff" or "CreateContainerConfigError")
                {
                    return $"Pod '{pod.Metadata.Name}' waiting ({waiting.Reason}): {waiting.Message}";
                }
            }
        }

        return null;
    }
}
