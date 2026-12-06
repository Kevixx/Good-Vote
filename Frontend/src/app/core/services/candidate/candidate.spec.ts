import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CandidateService } from './candidate.service';
import { environment } from '../../../../environments/environment';
import { CreateCandidateDto } from '../../../shared/dtos/create-candidacy-dto';
import { CandidateDto } from '../../../shared/dtos/candidacy-dto';

describe('CandidateService', () => {
  let service: CandidateService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CandidateService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should send a POST request to create a profile', () => {
    const mockDto: CreateCandidateDto = {
      firstName: 'John',
      lastName: 'Doe',
      bio: 'This is a test bio.',
      linkedInUrl: '',
      agenda: 'This is a test agenda.',
      keyWords: [],
      beliefs: ['Climate Action'],
      partyIds: [],
      elections: [],
    };
    const mockResponse = { id: '123', message: 'Profile created' };

    service.createCandidateProfile(mockDto).subscribe((res) => {
      expect(res).toEqual(mockResponse);
    });

    const req = httpMock.expectOne(`${environment.apiUrl}/candidate`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(mockDto);
    req.flush(mockResponse);
  });

  it('should send a PUT request to update a profile', () => {
    const mockDto: CandidateDto = {
      id: '123',
      firstName: 'John',
      lastName: 'Doe',
      bio: 'Updated bio content here.',
      linkedInUrl: 'https://linkedin.com/in/johndoe',
      agenda: 'Updated agenda content here.',
      keyWords: ['Climate'],
      beliefs: ['Climate Action'],
      partyIds: ['party-1'],
    };

    service.updateCandidateProfile(mockDto).subscribe((res) => {
      expect(res).toEqual(mockDto);
    });

    const req = httpMock.expectOne(`${environment.apiUrl}/candidate`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(mockDto);
    req.flush(mockDto);
  });

  it('should send a DELETE request to remove a profile', () => {
    const mockResponse = { message: 'Profile deleted successfully.' };

    service.deleteCandidateProfile().subscribe((res) => {
      expect(res).toEqual(mockResponse);
    });

    const req = httpMock.expectOne(`${environment.apiUrl}/candidate`);
    expect(req.request.method).toBe('DELETE');
    req.flush(mockResponse);
  });

  it('should send GET requests for my profile, by id, and candidacy status', () => {
    const mockResponse: CandidateDto = {
      id: '123',
      firstName: 'John',
      lastName: 'Doe',
      agenda: 'Test agenda',
      partyIds: [],
    };

    service.getMyCandidateProfile().subscribe((profile) => expect(profile).toEqual(mockResponse));
    httpMock.expectOne(`${environment.apiUrl}/candidate`).flush(mockResponse);

    service.getCandidateById('123').subscribe((profile) => expect(profile).toEqual(mockResponse));
    httpMock.expectOne(`${environment.apiUrl}/candidate/123`).flush(mockResponse);

    service.checkCandidacy().subscribe((isCandidate) => expect(isCandidate).toBe(true));
    httpMock.expectOne(`${environment.apiUrl}/candidate/isCandidate`).flush({ isCandidate: true });

    service.getBeliefPool().subscribe((pool) => expect(pool).toEqual(['Climate Action', 'Open Science']));
    httpMock.expectOne(`${environment.apiUrl}/candidate/beliefs`).flush(['Climate Action', 'Open Science']);
  });

  it('should fetch all candidates with or without multi-facet filter query params', () => {
    const mockCandidates: CandidateDto[] = [
      { id: 'cand-1', firstName: 'Ada', lastName: 'Lovelace', agenda: 'Science reform', partyIds: [] },
    ];

    service.getAllCandidates().subscribe((res) => expect(res).toEqual(mockCandidates));
    const unfilteredReq = httpMock.expectOne(`${environment.apiUrl}/candidate/all`);
    expect(unfilteredReq.request.params.keys()).toHaveLength(0);
    unfilteredReq.flush(mockCandidates);

    service
      .getAllCandidates({
        q: 'Ada',
        beliefs: ['Education', 'Climate Action'],
        electionId: 'el-1',
        scope: 'National',
        position: 'Parliament',
        partyId: 'party-1',
      })
      .subscribe((res) => expect(res).toEqual(mockCandidates));

    const filteredReq = httpMock.expectOne(
      (r) =>
        r.url === `${environment.apiUrl}/candidate/all` &&
        r.params.get('q') === 'Ada' &&
        r.params.getAll('beliefs')?.join(',') === 'Education,Climate Action' &&
        r.params.get('electionId') === 'el-1' &&
        r.params.get('scope') === 'National' &&
        r.params.get('position') === 'Parliament' &&
        r.params.get('partyId') === 'party-1',
    );
    expect(filteredReq.request.method).toBe('GET');
    filteredReq.flush(mockCandidates);
  });
});
