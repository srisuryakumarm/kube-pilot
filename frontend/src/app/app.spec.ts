import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';

describe('App shell', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([])]
    }).compileComponents();
  });

  it('creates the app shell', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('renders KubePilot brand and navigation links', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('KubePilot');
    expect(el.textContent).toContain('Dashboard');
    expect(el.textContent).toContain('Clusters');
    expect(el.textContent).toContain('Applications');
    expect(el.textContent).toContain('Deployments');
    expect(el.textContent).toContain('kube-pilot-dev');
  });
});
