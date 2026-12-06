import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { CandidateDetailComponent } from './candidate-detail';
import { CandidateService } from '../../../core/services/candidate/candidate.service';
import { PromiseService } from '../../../core/services/promise/promise.service';
import { CandidateDto } from '../../../shared/dtos/candidacy-dto';
import { CandidateScorecardDto } from '../../../shared/dtos/promise-dto';

describe('CandidateDetailComponent', () => {
  let component: CandidateDetailComponent;
  let fixture: ComponentFixture<CandidateDetailComponent>;
  let mockCandidateService: {
    getCandidateById: ReturnType<typeof vi.fn>;
    getMyCandidateProfile: ReturnType<typeof vi.fn>;
  };
  let mockPromiseService: {
    getCandidateScorecard: ReturnType<typeof vi.fn>;
    createPromise: ReturnType<typeof vi.fn>;
    updatePromiseStatus: ReturnType<typeof vi.fn>;
  };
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

  const sampleScorecard: CandidateScorecardDto = {
    candidateId: 'cand-1',
    totalPoints: 12,
    totalPromises: 1,
    fulfilledCount: 1,
    inProgressCount: 0,
    proposedCount: 0,
    compromisedCount: 0,
    brokenCount: 0,
    fulfillmentRatePercent: 100,
    promises: [
      {
        id: 'pr-1',
        candidateProfileId: 'cand-1',
        title: 'Open School Data',
        details: 'Publish annual school budgets openly.',
        topic: 'Education',
        status: 'Proposed',
        createdAt: '2026-12-01T00:00:00Z',
        updatedAt: '2026-12-01T00:00:00Z',
        statusHistory: [
          {
            id: 'h-1',
            previousStatus: 'Proposed',
            newStatus: 'InProgress',
            rationale: 'Draft bill submitted.',
            evidenceUrl: 'https://parliament.example/bill-1',
            changedAt: '2026-12-05T00:00:00Z',
          },
        ],
      },
    ],
    recentActions: [
      {
        id: 'n-1',
        title: 'Fulfilled: Open School Data',
        summary: 'Passed education transparency amendment.',
        type: 'PromiseUpdate',
        outcome: 'Positive',
        scope: 'National',
        isRelevantToPromise: true,
        basePoints: 6,
        promiseMultiplier: 2,
        awardedPoints: 12,
        publishedAt: '2026-12-05T00:00:00Z',
      },
    ],
  };

  const setup = async (
    routeId: string | null,
    response$ = of(sampleCandidate),
    myProfile: CandidateDto | null = null,
  ) => {
    mockCandidateService = {
      getCandidateById: vi.fn().mockReturnValue(response$),
      getMyCandidateProfile: vi.fn().mockReturnValue(of(myProfile)),
    };
    mockPromiseService = {
      getCandidateScorecard: vi.fn().mockReturnValue(of(sampleScorecard)),
      createPromise: vi.fn().mockReturnValue(of(sampleScorecard.promises[0])),
      updatePromiseStatus: vi.fn().mockReturnValue(of(sampleScorecard.promises[0])),
    };
    mockRouter = { navigate: vi.fn() };

    await TestBed.resetTestingModule();
    await TestBed.configureTestingModule({
      imports: [CandidateDetailComponent],
      providers: [
        provideTranslateService(),
        { provide: CandidateService, useValue: mockCandidateService },
        { provide: PromiseService, useValue: mockPromiseService },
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

  it('loads and renders candidate details, scorecard, promises, and recent actions', async () => {
    await setup('cand-1');

    expect(component.isLoading()).toBe(false);
    expect(component.notFound()).toBe(false);
    expect(component.isOwner()).toBe(false);
    expect(component.scorecard()?.totalPoints).toBe(12);
    expect(fixture.nativeElement.textContent).toContain('Ada Lovelace');
    expect(fixture.nativeElement.textContent).toContain('Open School Data');
    expect(fixture.nativeElement.textContent).toContain('+12 pts');
  });

  it('allows the owning candidate to publish a promise and update promise status with evidence', async () => {
    await setup('cand-1', of(sampleCandidate), sampleCandidate);

    expect(component.isOwner()).toBe(true);

    component.toggleAddPromise();
    component.submitPromise(); // invalid empty
    expect(mockPromiseService.createPromise).not.toHaveBeenCalled();

    component.promiseForm.patchValue({
      title: 'Expand Clean Transit',
      details: 'Fund 100 electric buses across municipal routes by 2028.',
      topic: 'Climate Action',
    });
    component.submitPromise();
    expect(mockPromiseService.createPromise).toHaveBeenCalledOnce();
    expect(component.showAddPromise()).toBe(false);

    component.openStatusEditor('pr-1', 'Proposed');
    expect(component.editingPromiseId()).toBe('pr-1');
    component.submitStatusUpdate('pr-1'); // invalid empty rationale
    expect(mockPromiseService.updatePromiseStatus).not.toHaveBeenCalled();

    component.statusForm.patchValue({
      newStatus: 'Fulfilled',
      rationale: 'Clean transit budget formally approved by city council.',
      evidenceUrl: 'https://city.example/minutes',
    });
    component.submitStatusUpdate('pr-1');
    expect(mockPromiseService.updatePromiseStatus).toHaveBeenCalledWith(
      'pr-1',
      expect.objectContaining({ newStatus: 'Fulfilled' }),
    );
    expect(component.editingPromiseId()).toBeNull();
  });

  it('surfaces errors when creating or updating promises fails', async () => {
    await setup('cand-1', of(sampleCandidate), sampleCandidate);

    mockPromiseService.createPromise.mockReturnValue(
      throwError(() => ({ error: { message: 'Validation failed' } })),
    );
    component.promiseForm.patchValue({
      title: 'Valid Promise Title',
      details: 'Valid details over fifteen characters long.',
      topic: 'Education',
    });
    component.submitPromise();
    expect(component.promiseError()).toBe('Validation failed');

    mockPromiseService.updatePromiseStatus.mockReturnValue(
      throwError(() => ({ error: { message: 'Already in status' } })),
    );
    component.statusForm.patchValue({
      newStatus: 'Broken',
      rationale: 'Explanation longer than ten characters.',
    });
    component.submitStatusUpdate('pr-1');
    expect(component.promiseError()).toBe('Already in status');
  });

  it('shows not-found state when route param is missing or API fails, and navigates back', async () => {
    await setup(null);
    expect(component.notFound()).toBe(true);
    expect(mockCandidateService.getCandidateById).not.toHaveBeenCalled();

    await setup('missing-id', throwError(() => ({ status: 404 })));
    expect(component.notFound()).toBe(true);

    component.goBack();
    expect(mockRouter.navigate).toHaveBeenCalledWith(['/dashboard']);
  });
});
