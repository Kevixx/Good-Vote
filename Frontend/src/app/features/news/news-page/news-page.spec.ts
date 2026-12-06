import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';
import '../../../../test-setup';

import { NewsPageComponent } from './news-page';
import { NewsService } from '../../../core/services/news/news.service';
import { CandidateService } from '../../../core/services/candidate/candidate.service';
import { ElectionService } from '../../../core/services/election/election.service';
import { AccountabilityScoreboardDto, NewsItemDto } from '../../../shared/dtos/news-dto';

describe('NewsPageComponent', () => {
  let component: NewsPageComponent;
  let fixture: ComponentFixture<NewsPageComponent>;
  let mockNewsService: {
    getNews: ReturnType<typeof vi.fn>;
    getScoreboard: ReturnType<typeof vi.fn>;
    createNewsItem: ReturnType<typeof vi.fn>;
  };
  let mockCandidateService: { getAllCandidates: ReturnType<typeof vi.fn> };
  let mockElectionService: { getAllElections: ReturnType<typeof vi.fn> };

  const sampleNews: NewsItemDto[] = [
    {
      id: 'n-1',
      title: 'Passed Solar Transit Funding',
      summary: 'Voted yes on expanding clean electric buses across Copenhagen.',
      type: 'PoliticalAction',
      outcome: 'Positive',
      scope: 'Municipal',
      country: 'Denmark',
      city: 'Copenhagen',
      isRelevantToPromise: true,
      promiseReference: 'Clean public transit by 2027',
      basePoints: 5,
      promiseMultiplier: 2,
      awardedPoints: 10,
      candidateProfileId: 'cand-1',
      candidateName: 'Ada Lovelace',
      publishedAt: '2026-12-06T08:00:00Z',
    },
  ];
  const sampleScoreboard: AccountabilityScoreboardDto = {
    candidates: [
      {
        candidateId: 'cand-1',
        candidateName: 'Ada Lovelace',
        totalPoints: 10,
        actionsCount: 1,
        promiseRelevantActionsCount: 1,
      },
    ],
    parties: [
      {
        partyId: 'p-1',
        partyName: 'Green Future',
        memberCount: 1,
        totalPoints: 10,
        averagePointsPerMember: 10,
      },
    ],
  };

  beforeEach(async () => {
    localStorage.clear();
    mockNewsService = {
      getNews: vi.fn().mockReturnValue(of(sampleNews)),
      getScoreboard: vi.fn().mockReturnValue(of(sampleScoreboard)),
      createNewsItem: vi.fn().mockReturnValue(of(sampleNews[0])),
    };
    mockCandidateService = {
      getAllCandidates: vi
        .fn()
        .mockReturnValue(of([{ id: 'cand-1', firstName: 'Ada', lastName: 'Lovelace', agenda: 'Clean energy', partyIds: [] }])),
    };
    mockElectionService = {
      getAllElections: vi.fn().mockReturnValue(of([])),
    };

    await TestBed.configureTestingModule({
      imports: [NewsPageComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: NewsService, useValue: mockNewsService },
        { provide: CandidateService, useValue: mockCandidateService },
        { provide: ElectionService, useValue: mockElectionService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(NewsPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads news feed and accountability scoreboard on init', () => {
    expect(component).toBeTruthy();
    expect(component.isLoading()).toBe(false);
    expect(component.newsItems()).toHaveLength(1);
    expect(component.scoreboard().candidates[0].totalPoints).toBe(10);
    expect(component.scoreboard().parties[0].averagePointsPerMember).toBe(10);
  });

  it('applies, persists, and clears changeable location filters and type filters', () => {
    component.locationScope.set('Municipal');
    component.locationCountry.set('Denmark');
    component.locationCity.set('Copenhagen');
    component.applyLocation();

    expect(component.hasLocationFilter()).toBe(true);
    expect(component.activeLocationSummary()).toContain('Copenhagen');
    expect(mockNewsService.getNews).toHaveBeenLastCalledWith(
      expect.objectContaining({
        scope: 'Municipal',
        country: 'Denmark',
        city: 'Copenhagen',
      }),
    );

    component.selectType('PoliticalAction');
    component.togglePromiseRelevantOnly();
    expect(mockNewsService.getNews).toHaveBeenLastCalledWith(
      expect.objectContaining({
        type: 'PoliticalAction',
        promiseRelevantOnly: true,
      }),
    );

    component.clearLocation();
    expect(component.hasLocationFilter()).toBe(false);
  });

  it('calculates transparent score previews matching backend scoring rules', () => {
    // Election announcements always preview 0 pts
    component.composerForm.patchValue({
      type: 'ElectionAnnouncement',
      outcome: 'Positive',
      candidateProfileId: 'cand-1',
      isRelevantToPromise: true,
    });
    expect(component.previewPoints()).toBe(0);

    // Standard political action
    component.composerForm.patchValue({
      type: 'PoliticalAction',
      outcome: 'Positive',
      candidateProfileId: 'cand-1',
      isRelevantToPromise: false,
    });
    expect(component.previewPoints()).toBe(5);

    // Promise-relevant political action gets 2x
    component.composerForm.patchValue({ isRelevantToPromise: true });
    expect(component.previewPoints()).toBe(10);

    // Negative promise update gets -12
    component.composerForm.patchValue({ type: 'PromiseUpdate', outcome: 'Negative' });
    expect(component.previewPoints()).toBe(-12);
  });

  it('validates composer form, publishes valid entries, and surfaces errors', () => {
    component.toggleComposer();
    expect(component.showComposer()).toBe(true);

    component.onPublish(); // invalid empty form
    expect(mockNewsService.createNewsItem).not.toHaveBeenCalled();

    component.composerForm.patchValue({
      title: 'Clean Transit Funding Passed',
      summary: 'City council voted to expand clean electric bus routes across downtown.',
      type: 'PoliticalAction',
      outcome: 'Positive',
      scope: 'Municipal',
      country: 'Denmark',
      city: 'Copenhagen',
      candidateProfileId: 'cand-1',
      isRelevantToPromise: true,
      promiseReference: 'Clean public transit',
    });

    component.onPublish();
    expect(mockNewsService.createNewsItem).toHaveBeenCalledOnce();
    expect(component.showComposer()).toBe(false);

    // Error branch
    mockNewsService.createNewsItem.mockReturnValue(
      throwError(() => ({ error: { message: 'Promise update requires a candidate' } })),
    );
    component.toggleComposer();
    component.composerForm.patchValue({
      title: 'Broken Promise Entry',
      summary: 'Candidate voted against their own published manifesto commitment.',
      type: 'PromiseUpdate',
      outcome: 'Negative',
    });
    component.onPublish();
    expect(component.errorMessage()).toBe('Promise update requires a candidate');
    expect(component.isSubmitting()).toBe(false);
  });
});
