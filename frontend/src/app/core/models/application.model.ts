import { Deployment } from './deployment.model';

export interface ApplicationItem {
  id: string;
  name: string;
  description: string | null;
  repositoryUrl: string | null;
  containerImage: string;
  defaultImageTag: string;
  containerPort: number;
  clusterId: string;
  clusterName: string;
  namespace: string;
  status: string;
  createdAt: string;
  updatedAt: string;
  deploymentCount: number;
}

export interface ApplicationDetail extends Omit<ApplicationItem, 'deploymentCount'> {
  deployments: Deployment[];
}

export interface CreateApplicationRequest {
  name: string;
  description?: string | null;
  repositoryUrl?: string | null;
  containerImage: string;
  defaultImageTag: string;
  containerPort: number;
  clusterId: string;
  namespace?: string | null;
}

export type UpdateApplicationRequest = CreateApplicationRequest;
