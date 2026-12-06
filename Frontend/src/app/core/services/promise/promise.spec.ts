import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { PromiseService } from './promise.service';
import { environment } from '../../../../environments/environment';
import {
  CandidatePromiseDto,
  CandidateScorecardDto,
  CreatePromiseDto,
  UpdatePromiseStatusDto,
} from '../../../shared/dtos/promise-dto';

describe('PromiseService', () => {
  let service: PromiseService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(PromiseService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('fetches candidate scorecard, my promises, creates promises, and updates status', () => {
    const promiseDto: CandidatePromiseDto = {
      id: 'pr-1',
      candidateProfileId: 'cand-1',
      title: 'Open municipal budgets',
      details: 'Publish line-item city spending online every quarter.',
      topic: 'Anti-Corruption',
      status: 'Proposed',
      createdAt: '2026-12-06T08:00:00Z',
      updatedAt: '2026-12-06T08:00:00Z',
      statusHistory: [],
    };
    const scorecard: CandidateScorecardDto = {
      candidateId: 'cand-1',
      totalPoints: 12,
      totalPromises: 1,
      fulfilledCount: 1,
      inProgressCount: 0,
      proposedCount: 0,
      compromisedCount: 0,
      brokenCount: 0,
      fulfillmentRatePercent: 100,
      promises: [promiseDto],
      recentActions: [],
    };

    service.getCandidateScorecard('cand-1').subscribe((res) => expect(res).toEqual(scorecard));
    httpMock.expectOne(`${environment.apiUrl}/promise/candidate/cand-1`).flush(scorecard);

    service.getMyPromises().subscribe((res) => expect(res).toEqual([promiseDto]));
    httpMock.expectOne(`${environment.apiUrl}/promise/mine`).flush([promiseDto]);

    const createPayload: CreatePromiseDto = {
      title: promiseDto.title,
      details: promiseDto.details,
      topic: promiseDto.topic,
    };
    service.createPromise(createPayload).subscribe((res) => expect(res).toEqual(promiseDto));
    const postReq = httpMock.expectOne(`${environment.apiUrl}/promise`);
    expect(postReq.request.method).toBe('POST');
    expect(postReq.request.body).toEqual(createPayload);
    postReq.flush(promiseDto);

    const statusPayload: UpdatePromiseStatusDto = {
      newStatus: 'Fulfilled',
      rationale: 'Portal launched and public datasets verified.',
      evidenceUrl: 'https://data.example.gov',
    };
    service
      .updatePromiseStatus('pr-1', statusPayload)
      .subscribe((res) => expect(res.status).toBe('Fulfilled'));
    const putReq = httpMock.expectOne(`${environment.apiUrl}/promise/pr-1/status`);
    expect(putReq.request.method).toBe('PUT');
    expect(putReq.request.body).toEqual(statusPayload);
    putReq.flush({ ...promiseDto, status: 'Fulfilled' });
  });
});
