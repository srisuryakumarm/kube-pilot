export interface Cluster {
  id: string;
  name: string;
  contextName: string;
  apiServerEndpoint: string | null;
  kubernetesVersion: string | null;
  defaultNamespace: string;
  status: string;
  lastHealthCheckAt: string | null;
  createdAt: string;
  updatedAt: string;
  applicationCount: number;
}

export interface CreateClusterRequest {
  name: string;
  contextName: string;
  defaultNamespace?: string | null;
}

export interface UpdateClusterRequest {
  name: string;
  contextName: string;
  defaultNamespace?: string | null;
}

export interface ClusterHealthResult {
  clusterId: string;
  contextName: string;
  status: string;
  isReachable: boolean;
  namespaceExists: boolean;
  targetNamespace: string;
  kubernetesVersion: string | null;
  apiServerEndpoint: string | null;
  message: string | null;
  checkedAt: string;
}

export interface AvailableClusterContext {
  contextName: string;
  apiServerEndpoint: string | null;
  isCurrentContext: boolean;
  alreadyRegistered: boolean;
}
