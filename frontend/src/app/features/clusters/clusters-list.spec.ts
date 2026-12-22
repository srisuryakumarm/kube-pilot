import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { ClusterService } from '../../core/services/cluster.service';
import { ClustersListPage } from './clusters-list';

describe('ClustersListPage form validation', () => {
  it('marks required controls invalid on empty submit and does not call create API', async () => {
    let createCalls = 0;
    const mockService = {
      getAll: () => of([]),
      getAvailableContexts: () => of([]),
      create: () => {
        createCalls++;
        return of({});
      }
    };

    await TestBed.configureTestingModule({
      imports: [ClustersListPage],
      providers: [
        provideRouter([]),
        { provide: ClusterService, useValue: mockService }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(ClustersListPage);
    fixture.detectChanges();
    await fixture.whenStable();

    const component = fixture.componentInstance as unknown as {
      toggleForm: () => void;
      submit: () => void;
      form: { invalid: boolean };
    };
    component.toggleForm();
    component.submit();
    fixture.detectChanges();

    expect(component.form.invalid).toBe(true);
    expect(createCalls).toBe(0);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Cluster name is required');
  });
});
