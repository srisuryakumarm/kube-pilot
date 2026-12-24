import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { ApplicationService } from './application.service';
import { ClusterService } from './cluster.service';
import { DashboardService } from './dashboard.service';
import { DeploymentService } from './deployment.service';

describe('Core API services', () => {
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('DashboardService fetches dashboard summary from API', () => {
    const service = TestBed.inject(DashboardService);
    let total = -1;

    service.getDashboard().subscribe(data => (total = data.summary.totalClusters));
    const req = httpMock.expectOne(`${environment.apiBaseUrl}/dashboard`);
    expect(req.request.method).toBe('GET');
    req.flush({
      summary: { totalClusters: 2, connectedClusters: 1, totalApplications: 3, activeDeployments: 1, failedDeployments: 0 },
      clusters: [],
      applications: [],
      recentDeployments: []
    });

    expect(total).toBe(2);
  });

  it('ClusterService posts registration requests and triggers health check', () => {
    const service = TestBed.inject(ClusterService);

    service.create({ name: 'Local', contextName: 'docker-desktop', defaultNamespace: 'kube-pilot-dev' }).subscribe();
    const postReq = httpMock.expectOne(`${environment.apiBaseUrl}/clusters`);
    expect(postReq.request.method).toBe('POST');
    expect(postReq.request.body.contextName).toBe('docker-desktop');
    postReq.flush({ id: 'c1', name: 'Local', contextName: 'docker-desktop', status: 'Connected' });

    service.checkHealth('c1').subscribe();
    const healthReq = httpMock.expectOne(`${environment.apiBaseUrl}/clusters/c1/health`);
    expect(healthReq.request.method).toBe('GET');
    healthReq.flush({ clusterId: 'c1', status: 'Connected', isReachable: true });
  });

  it('ApplicationService lists and creates applications', () => {
    const service = TestBed.inject(ApplicationService);

    service.create({
      name: 'nginx-demo',
      containerImage: 'nginx',
      defaultImageTag: 'alpine',
      containerPort: 80,
      clusterId: 'c1',
      namespace: 'kube-pilot-dev'
    }).subscribe();

    const req = httpMock.expectOne(`${environment.apiBaseUrl}/applications`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body.containerPort).toBe(80);
    req.flush({ id: 'a1', name: 'nginx-demo' });
  });

  it('DeploymentService passes query filters and posts deployments', () => {
    const service = TestBed.inject(DeploymentService);

    service.getAll({ applicationId: 'a1', limit: 20 }).subscribe();
    const getReq = httpMock.expectOne(`${environment.apiBaseUrl}/deployments?applicationId=a1&limit=20`);
    expect(getReq.request.method).toBe('GET');
    getReq.flush([]);

    service.deploy({ applicationId: 'a1', clusterId: 'c1', version: 'alpine', replicas: 1 }).subscribe();
    const postReq = httpMock.expectOne(`${environment.apiBaseUrl}/deployments`);
    expect(postReq.request.method).toBe('POST');
    postReq.flush({ id: 'd1', status: 'Succeeded' });
  });
});
