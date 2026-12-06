import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { NewsService } from './news.service';
import { environment } from '../../../../environments/environment';
import {
  AccountabilityScoreboardDto,
  CreateNewsItemDto,
  NewsItemDto,
} from '../../../shared/dtos/news-dto';

describe('NewsService', () => {
  let service: NewsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(NewsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('fetches news with or without location and type query params', () => {
    const items: NewsItemDto[] = [
      {
        id: 'n-1',
        title: 'Clean Transit Vote',
        summary: 'Voted in favor of clean public buses.',
        type: 'PoliticalAction',
        outcome: 'Positive',
        scope: 'Municipal',
        country: 'Denmark',
        city: 'Copenhagen',
        isRelevantToPromise: true,
        basePoints: 5,
        promiseMultiplier: 2,
        awardedPoints: 10,
        publishedAt: '2026-12-06T08:00:00Z',
      },
    ];

    service.getNews().subscribe((res) => expect(res).toEqual(items));
    httpMock.expectOne(`${environment.apiUrl}/news`).flush(items);

    service
      .getNews({
        scope: 'Municipal',
        country: 'Denmark',
        region: 'Capital',
        city: 'Copenhagen',
        type: 'PoliticalAction',
        candidateId: 'cand-1',
        electionId: 'el-1',
        promiseRelevantOnly: true,
      })
      .subscribe((res) => expect(res).toEqual(items));

    const req = httpMock.expectOne(
      (r) =>
        r.url === `${environment.apiUrl}/news` &&
        r.params.get('scope') === 'Municipal' &&
        r.params.get('country') === 'Denmark' &&
        r.params.get('region') === 'Capital' &&
        r.params.get('city') === 'Copenhagen' &&
        r.params.get('type') === 'PoliticalAction' &&
        r.params.get('candidateId') === 'cand-1' &&
        r.params.get('electionId') === 'el-1' &&
        r.params.get('promiseRelevantOnly') === 'true',
    );
    expect(req.request.method).toBe('GET');
    req.flush(items);
  });

  it('fetches accountability scoreboard and publishes new news items', () => {
    const scoreboard: AccountabilityScoreboardDto = {
      candidates: [
        {
          candidateId: 'cand-1',
          candidateName: 'Ada Lovelace',
          totalPoints: 12,
          actionsCount: 1,
          promiseRelevantActionsCount: 1,
        },
      ],
      parties: [
        {
          partyId: 'p-1',
          partyName: 'Civic Party',
          memberCount: 1,
          totalPoints: 12,
          averagePointsPerMember: 12,
        },
      ],
    };

    service.getScoreboard().subscribe((res) => expect(res).toEqual(scoreboard));
    httpMock.expectOne(`${environment.apiUrl}/news/scores`).flush(scoreboard);

    const payload: CreateNewsItemDto = {
      title: 'Election Dates Published',
      summary: 'Official dates for the upcoming vote have been announced.',
      type: 'ElectionAnnouncement',
      outcome: 'Neutral',
      scope: 'National',
      isRelevantToPromise: false,
    };

    service.createNewsItem(payload).subscribe((res) => expect(res.title).toBe(payload.title));
    const postReq = httpMock.expectOne(`${environment.apiUrl}/news`);
    expect(postReq.request.method).toBe('POST');
    expect(postReq.request.body).toEqual(payload);
    postReq.flush({ ...payload, id: 'n-2', basePoints: 0, promiseMultiplier: 1, awardedPoints: 0, publishedAt: '2026-12-06T08:00:00Z' });

    service.reactToNewsItem('n-2', 'Support').subscribe((res) => expect(res.supportCount).toBe(1));
    const reactReq = httpMock.expectOne(`${environment.apiUrl}/news/n-2/react`);
    expect(reactReq.request.method).toBe('POST');
    expect(reactReq.request.body).toEqual({ reactionType: 'Support' });
    reactReq.flush({ ...payload, id: 'n-2', supportCount: 1, basePoints: 0, promiseMultiplier: 1, awardedPoints: 0, publishedAt: '2026-12-06T08:00:00Z' });

    service
      .summarizeLaw({ title: 'Transit Law', documentText: 'Electric buses for every municipality by 2029.' })
      .subscribe((res) => expect(res.engine).toBe('StructuredFallback'));
    const sumReq = httpMock.expectOne(`${environment.apiUrl}/news/summarize-law`);
    expect(sumReq.request.method).toBe('POST');
    sumReq.flush({ plainLanguageSummary: 'Plain summary', keyImpacts: ['Clean buses'], engine: 'StructuredFallback' });
  });
});
