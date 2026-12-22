export interface Deployment {
  id: string;
  applicationId: string;
  applicationName: string;
  clusterId: string;
  clusterName: string;
  version: string;
  image: string;
  namespace: string;
  kubernetesDeploymentName: string;
  serviceName: string | null;
  servicePort: number | null;
  replicas: number;
  readyReplicas: number;
  containerPort: number;
  deploymentTimeoutSeconds: number;
  status: string;
  errorMessage: string | null;
  requestedAt: string;
  completedAt: string | null;
  createdAt: string;
}

export interface CreateDeploymentRequest {
  applicationId: string;
  clusterId: string;
  imageRepository?: string | null;
  version: string;
  replicas?: number;
  timeoutSeconds?: number;
}
