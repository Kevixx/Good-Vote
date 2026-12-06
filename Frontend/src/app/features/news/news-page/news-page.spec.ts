import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';
import '../../../../test-setup';

import { NewsPageComponent } from './news-page';
import { NewsService } from '../../../core/services/news/news.service';
import { AccountabilityScoreboardDto, NewsItemDto } from '../../../shared/dtos/news-dto';

describe('NewsPageComponent', () => {
  let component: NewsPageComponent;
  let fixture: ComponentFixture<NewsPageComponent>;
  let mockNewsService: {
    getNews: ReturnType<typeof vi.fn>;
    getScoreboard: ReturnType<typeof vi.fn>;
    reactToNewsItem: ReturnType<typeof vi.fn>;
  };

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
      sourceName: 'Folketinget Open Data',
      sourceTier: 'Tier1Official',
      sourceOwnership: 'Danish Parliament',
      sourceUrl: 'https://oda.ft.dk/api/Sag(1)',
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
      reactToNewsItem: vi.fn().mockReturnValue(of({ ...sampleNews[0], supportCount: 1 })),
    };

    await TestBed.configureTestingModule({
      imports: [NewsPageComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: NewsService, useValue: mockNewsService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(NewsPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads read-only official news feed and scoreboard without user composer', () => {
    expect(component).toBeTruthy();
    expect(component.isLoading()).toBe(false);
    expect(component.newsItems()).toHaveLength(1);
    expect(component.scoreboard().candidates[0].totalPoints).toBe(10);
    expect(component.scoreboard().parties[0].averagePointsPerMember).toBe(10);

    const host: HTMLElement = fixture.nativeElement;
    expect(host.querySelector('.composer-card')).toBeNull();
    expect(host.querySelector('.official-badge')).toBeTruthy();
    expect(host.querySelector('.source-tier-pill')?.textContent).toContain('Tier1Official');
  });

  it('applies, persists, and clears changeable location filters and type filters', () => {
    component.locationScope.set('Municipal');
    component.locationCountry.set('Denmark');
    component.locationRegion.set('Hovedstaden');
    component.locationCity.set('Copenhagen');
    component.applyLocation();

    expect(component.hasLocationFilter()).toBe(true);
    expect(component.activeLocationSummary()).toContain('Copenhagen');
    expect(mockNewsService.getNews).toHaveBeenLastCalledWith(
      expect.objectContaining({
        scope: 'Municipal',
        country: 'Denmark',
        region: 'Hovedstaden',
        city: 'Copenhagen',
      }),
    );

    component.selectType('LawOrReform');
    component.togglePromiseRelevantOnly();
    expect(mockNewsService.getNews).toHaveBeenLastCalledWith(
      expect.objectContaining({
        type: 'LawOrReform',
        promiseRelevantOnly: true,
      }),
    );

    component.clearLocation();
    expect(component.hasLocationFilter()).toBe(false);
  });

  it('renders Law/Reform AI summaries, attached politicians, official provenance, and peer verification controls', () => {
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
        sourceName: 'Folketinget Open Data',
        sourceTier: 'Tier1Official',
        sourceOwnership: 'Danish Parliament',
        aiSummary: 'Funds 150 electric buses and lowers student transit fares.',
        electionTitle: 'Copenhagen 2026',
        sourceUrl: 'https://oda.ft.dk/api/Sag(2026)',
        basePoints: 0,
        promiseMultiplier: 1,
        awardedPoints: 0,
        effectivePoints: 2,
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
    fixture.detectChanges();

    const host: HTMLElement = fixture.nativeElement;
    expect(host.querySelector('.ai-summary-text')?.textContent).toContain('150 electric buses');
    expect(host.querySelector('.attachment-pill')?.textContent).toContain('Ada Lovelace');
    expect(host.querySelector('.peer-delta')?.textContent).toContain('+2 pts');
    expect(host.querySelector('.score-pill.neutral')).toBeTruthy();

    const verifyButtons = host.querySelectorAll<HTMLButtonElement>('.verify-btn');
    expect(verifyButtons.length).toBe(2);
    verifyButtons[0].click();
    expect(mockNewsService.reactToNewsItem).toHaveBeenCalledWith('law-1', 'Support');

    mockNewsService.reactToNewsItem.mockReturnValue(
      throwError(() => ({ error: { message: 'Cannot self-verify' } })),
    );
    verifyButtons[1].click();
    expect(component.reactionMessage()).toBe('Cannot self-verify');
  });
});
