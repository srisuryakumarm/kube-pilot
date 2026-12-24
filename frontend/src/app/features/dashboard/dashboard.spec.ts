import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { DashboardData } from '../../core/models/dashboard.model';
import { DashboardService } from '../../core/services/dashboard.service';
import { DashboardPage } from './dashboard';

describe('DashboardPage', () => {
  const sampleData: DashboardData = {
    summary: {
      totalClusters: 1,
      connectedClusters: 1,
      totalApplications: 2,
      activeDeployments: 1,
      failedDeployments: 1
    },
    clusters: [
      {
        id: 'c1',
        name: 'Docker Desktop',
        contextName: 'docker-desktop',
        defaultNamespace: 'kube-pilot-dev',
        status: 'Connected',
        kubernetesVersion: 'v1.36.1',
        lastHealthCheckAt: new Date().toISOString(),
        applicationCount: 2,
        failedDeploymentCount: 1
      }
    ],
    applications: [],
    recentDeployments: []
  };

  it('renders live metrics returned by DashboardService', async () => {
    await TestBed.configureTestingModule({
      imports: [DashboardPage],
      providers: [
        provideRouter([]),
        { provide: DashboardService, useValue: { getDashboard: () => of(sampleData) } }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(DashboardPage);
    fixture.detectChanges();
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Docker Desktop');
    expect(text).toContain('v1.36.1');
    expect(text).toContain('Connected');
    expect(text).toContain('Total Clusters');
  });

  it('shows error state and retry button when API fails', async () => {
    await TestBed.configureTestingModule({
      imports: [DashboardPage],
      providers: [
        provideRouter([]),
        { provide: DashboardService, useValue: { getDashboard: () => throwError(() => new Error('Backend offline')) } }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(DashboardPage);
    fixture.detectChanges();
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Could not load dashboard');
    expect(text).toContain('Backend offline');
    expect(text).toContain('Retry');
  });
});
