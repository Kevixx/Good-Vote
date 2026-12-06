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
    reactToNewsItem: ReturnType<typeof vi.fn>;
    summarizeLaw: ReturnType<typeof vi.fn>;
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
      reactToNewsItem: vi.fn().mockReturnValue(of({ ...sampleNews[0], supportCount: 1 })),
      summarizeLaw: vi.fn().mockReturnValue(
        of({
          plainLanguageSummary: 'Plain citizen summary of the reform.',
          keyImpacts: ['Funds electric buses'],
          engine: 'StructuredFallback',
        }),
      ),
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

  it('manages law politician attachments, summarizes laws with AI, and submits verified peer reactions', () => {
    component.attachCandidateId.set('cand-1');
    component.attachRole.set('Sponsored');
    component.attachOutcome.set('Positive');
    component.attachPromiseMatch.set(true);
    component.addLawAttachment();
    expect(component.lawAttachments()).toHaveLength(1);
    expect(component.getCandidateName('cand-1')).toBe('Ada Lovelace');

    component.removeLawAttachment('cand-1');
    expect(component.lawAttachments()).toHaveLength(0);

    // Too-short text blocked
    component.composerForm.controls.lawDocumentText.setValue('short');
    component.summarizeWithAi();
    expect(mockNewsService.summarizeLaw).not.toHaveBeenCalled();

    // Valid text summarized
    component.composerForm.controls.lawDocumentText.setValue(
      'This bill funds 150 electric municipal buses and lowers fares for students.',
    );
    component.summarizeWithAi();
    expect(mockNewsService.summarizeLaw).toHaveBeenCalledOnce();
    expect(component.composerForm.controls.aiSummary.value).toContain(
      'Plain citizen summary of the reform.',
    );

    // Peer verification reaction
    component.reactToItem('n-1', 'Support');
    expect(mockNewsService.reactToNewsItem).toHaveBeenCalledWith('n-1', 'Support');

    mockNewsService.reactToNewsItem.mockReturnValue(
      throwError(() => ({ error: { message: 'Cannot self-verify' } })),
    );
    component.reactToItem('n-1', 'Dispute');
    expect(component.reactionMessage()).toBe('Cannot self-verify');
  });

  it('renders Law/Reform composer, AI summary, attached politicians, and peer verification controls in DOM', () => {
    // Open composer in LawOrReform mode with an attached politician and render template
    component.toggleComposer();
    component.composerForm.patchValue({
      type: 'LawOrReform',
      outcome: 'Positive',
      title: 'Clean Transit Act 2026',
      summary: 'Funds 150 electric municipal buses across Copenhagen.',
      lawDocumentText: 'Section 1 allocates funding for 150 electric municipal buses.',
      aiSummary: 'Plain citizen summary of the reform.',
      isRelevantToPromise: true,
      promiseReference: 'Zero-emission buses',
    });
    component.attachCandidateId.set('cand-1');
    component.attachRole.set('Sponsored');
    component.attachOutcome.set('Positive');
    component.attachPromiseMatch.set(true);
    component.addLawAttachment();
    fixture.detectChanges();

    const host: HTMLElement = fixture.nativeElement;
    expect(host.querySelector('.composer-card')).toBeTruthy();
    expect(host.querySelector('.selected-tag')?.textContent).toContain('Ada Lovelace');

    // Switch back to PoliticalAction briefly to render single-candidate preview badge + error
    component.composerForm.patchValue({ type: 'PoliticalAction', candidateProfileId: 'cand-1' });
    component.errorMessage.set('Sample validation message');
    fixture.detectChanges();
    expect(host.querySelector('.points-preview')).toBeTruthy();
    expect(host.querySelector('.message.error')?.textContent).toContain('Sample validation message');

    // Render LawOrReform + ElectionAnnouncement cards in feed
    component.newsItems.set([
      {
        id: 'law-1',
        title: 'Clean Transit Act 2026',
        summary: 'Parliamentary bill expanding clean electric municipal buses.',
        type: 'LawOrReform',
        outcome: 'Positive',
        scope: 'Municipal',
        country: 'Denmark',
        city: 'Copenhagen',
        isRelevantToPromise: true,
        promiseReference: 'Zero-emission buses',
        basePoints: 0,
        promiseMultiplier: 1,
        awardedPoints: 0,
        effectivePoints: 2,
        aiSummary: 'Funds 150 electric buses and lowers student transit fares.',
        electionTitle: 'Copenhagen 2026',
        sourceUrl: 'https://example.org/bill-2026',
        supportCount: 2,
        disputeCount: 0,
        peerVerificationPoints: 2,
        politicianAttachments: [
          {
            candidateProfileId: 'cand-1',
            candidateName: 'Ada Lovelace',
            role: 'Sponsored',
            outcome: 'Positive',
            isRelevantToPromise: true,
            awardedPoints: 16,
          },
        ],
        publishedAt: '2026-12-06T09:00:00Z',
      },
      {
        id: 'ann-1',
        title: 'Election Date Announced',
        summary: 'Municipal voting opens November 18.',
        type: 'ElectionAnnouncement',
        outcome: 'Neutral',
        scope: 'Municipal',
        country: 'Denmark',
        isRelevantToPromise: false,
        basePoints: 0,
        promiseMultiplier: 1,
        awardedPoints: 0,
        publishedAt: '2026-12-06T07:00:00Z',
      },
    ]);
    component.showComposer.set(false);
    fixture.detectChanges();

    expect(host.querySelector('.ai-summary-text')?.textContent).toContain('150 electric buses');
    expect(host.querySelector('.attachment-pill')?.textContent).toContain('Ada Lovelace');
    expect(host.querySelector('.peer-delta')?.textContent).toContain('+2 pts');
    expect(host.querySelector('.score-pill.neutral')).toBeTruthy();

    const verifyButtons = host.querySelectorAll<HTMLButtonElement>('.verify-btn');
    expect(verifyButtons.length).toBe(2);
    verifyButtons[0].click();
    expect(mockNewsService.reactToNewsItem).toHaveBeenCalledWith('law-1', 'Support');
  });
});
