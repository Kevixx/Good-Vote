import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { ElectionService } from './election.service';
import { environment } from '../../../../environments/environment';
import { ElectionDto } from '../../../shared/dtos/election-dto';

describe('ElectionService', () => {
  let service: ElectionService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ElectionService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create an election via POST', () => {
    const mockDto = {
      title: '2026 General Election',
      description: 'This is a valid twenty character description.',
      scope: 'National',
      country: 'Denmark',
      positions: ['Parliament'],
      startDate: '2026-09-01T08:00',
      endDate: '2026-09-02T20:00',
    };
    const mockResponse: ElectionDto = { id: '123-abc', ...mockDto };

    service.createElection(mockDto).subscribe((res) => {
      expect(res).toEqual(mockResponse);
    });

    const req = httpMock.expectOne(`${environment.apiUrl}/election`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(mockDto);
    req.flush(mockResponse);
  });

  it('should fetch elections unfiltered, filtered by scope/country, and by id', () => {
    const election: ElectionDto = {
      id: 'el-1',
      title: 'EU Parliament',
      description: 'European vote',
      scope: 'Supranational',
      positions: ['EU Parliament'],
      startDate: '2029-06-01T08:00Z',
      endDate: '2029-06-04T20:00Z',
    };

    service.getAllElections().subscribe((res) => expect(res).toEqual([election]));
    httpMock.expectOne(`${environment.apiUrl}/election`).flush([election]);

    service.getAllElections('National', 'Denmark').subscribe((res) => expect(res).toEqual([election]));
    const filteredReq = httpMock.expectOne(
      (r) =>
        r.url === `${environment.apiUrl}/election` &&
        r.params.get('scope') === 'National' &&
        r.params.get('country') === 'Denmark',
    );
    filteredReq.flush([election]);

    service.getElectionById('el-1').subscribe((res) => expect(res).toEqual(election));
    httpMock.expectOne(`${environment.apiUrl}/election/el-1`).flush(election);
  });
});
