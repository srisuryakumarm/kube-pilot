export interface DashboardSummary {
  totalClusters: number;
  connectedClusters: number;
  totalApplications: number;
  activeDeployments: number;
  failedDeployments: number;
}

export interface ClusterHealthOverview {
  id: string;
  name: string;
  contextName: string;
  defaultNamespace: string;
  status: string;
  kubernetesVersion: string | null;
  lastHealthCheckAt: string | null;
  applicationCount: number;
  failedDeploymentCount: number;
}

export interface ApplicationStatusOverview {
  id: string;
  name: string;
  clusterName: string;
  namespace: string;
  containerImage: string;
  defaultImageTag: string;
  status: string;
  latestDeploymentStatus: string | null;
  lastDeployedAt: string | null;
}

export interface RecentDeployment {
  id: string;
  applicationId: string;
  applicationName: string;
  clusterId: string;
  clusterName: string;
  version: string;
  image: string;
  namespace: string;
  status: string;
  replicas: number;
  readyReplicas: number;
  requestedAt: string;
  completedAt: string | null;
}

export interface DashboardData {
  summary: DashboardSummary;
  clusters: ClusterHealthOverview[];
  applications: ApplicationStatusOverview[];
  recentDeployments: RecentDeployment[];
}
