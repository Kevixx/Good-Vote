import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { CandidateDetailComponent } from './candidate-detail';
import { CandidateService } from '../../../core/services/candidate/candidate.service';
import { CandidateDto } from '../../../shared/dtos/candidacy-dto';

describe('CandidateDetailComponent', () => {
  let component: CandidateDetailComponent;
  let fixture: ComponentFixture<CandidateDetailComponent>;
  let mockCandidateService: { getCandidateById: ReturnType<typeof vi.fn> };
  let mockRouter: { navigate: ReturnType<typeof vi.fn> };

  const sampleCandidate: CandidateDto = {
    id: 'cand-1',
    firstName: 'Ada',
    lastName: 'Lovelace',
    bio: 'Mathematician and open-governance advocate.',
    linkedInUrl: 'https://linkedin.com/in/ada',
    agenda: 'Modernizing education and transparent budgets.',
    beliefs: ['Education', 'Digital Privacy'],
    keyWords: ['Science'],
    partyIds: ['p-1'],
    partyNames: ['Forward Coalition'],
    elections: [
      {
        electionId: 'el-1',
        electionTitle: 'National Parliament 2027',
        electionScope: 'National',
        position: 'Parliament',
      },
    ],
  };

  const setup = async (routeId: string | null, response$ = of(sampleCandidate)) => {
    mockCandidateService = {
      getCandidateById: vi.fn().mockReturnValue(response$),
    };
    mockRouter = { navigate: vi.fn() };

    await TestBed.resetTestingModule();
    await TestBed.configureTestingModule({
      imports: [CandidateDetailComponent],
      providers: [
        provideTranslateService(),
        { provide: CandidateService, useValue: mockCandidateService },
        { provide: Router, useValue: mockRouter },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: { get: () => routeId } } },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CandidateDetailComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  };

  it('loads and displays candidate details, beliefs, parties, and elections', async () => {
    await setup('cand-1');

    expect(component.isLoading()).toBe(false);
    expect(component.notFound()).toBe(false);
    expect(component.candidate()).toEqual(sampleCandidate);
    expect(fixture.nativeElement.textContent).toContain('Ada Lovelace');
    expect(fixture.nativeElement.textContent).toContain('Forward Coalition');
    expect(fixture.nativeElement.textContent).toContain('National Parliament 2027');
  });

  it('shows not-found state when route param is missing or API returns error', async () => {
    await setup(null);
    expect(component.notFound()).toBe(true);
    expect(mockCandidateService.getCandidateById).not.toHaveBeenCalled();

    await setup('missing-id', throwError(() => ({ status: 404 })));
    expect(component.notFound()).toBe(true);
    expect(component.isLoading()).toBe(false);
  });

  it('navigates back to /dashboard when goBack is called', async () => {
    await setup('cand-1');
    component.goBack();
    expect(mockRouter.navigate).toHaveBeenCalledWith(['/dashboard']);
  });
});
