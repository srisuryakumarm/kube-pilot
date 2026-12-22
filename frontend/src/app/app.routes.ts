import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'dashboard'
  },
  {
    path: 'dashboard',
    loadComponent: () => import('./features/dashboard/dashboard').then(m => m.DashboardPage),
    title: 'Dashboard — KubePilot'
  },
  {
    path: 'clusters',
    loadComponent: () => import('./features/clusters/clusters-list').then(m => m.ClustersListPage),
    title: 'Clusters — KubePilot'
  },
  {
    path: 'clusters/:id',
    loadComponent: () => import('./features/clusters/cluster-detail').then(m => m.ClusterDetailPage),
    title: 'Cluster Details — KubePilot'
  },
  {
    path: 'applications',
    loadComponent: () => import('./features/applications/applications-list').then(m => m.ApplicationsListPage),
    title: 'Applications — KubePilot'
  },
  {
    path: 'applications/:id',
    loadComponent: () => import('./features/applications/application-detail').then(m => m.ApplicationDetailPage),
    title: 'Application Details — KubePilot'
  },
  {
    path: 'deployments',
    loadComponent: () => import('./features/deployments/deployments-list').then(m => m.DeploymentsListPage),
    title: 'Deployments — KubePilot'
  },
  {
    path: 'deployments/:id',
    loadComponent: () => import('./features/deployments/deployment-detail').then(m => m.DeploymentDetailPage),
    title: 'Deployment Details — KubePilot'
  },
  {
    path: '**',
    redirectTo: 'dashboard'
  }
];
