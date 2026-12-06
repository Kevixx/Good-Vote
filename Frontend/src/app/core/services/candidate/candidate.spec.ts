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
      partyIds: [],
    };
    const mockResponse = { id: '123', message: 'Profile created' };
    const expectedUrl = `${environment.apiUrl}/candidate`;

    service.createCandidateProfile(mockDto).subscribe((res) => {
      expect(res).toEqual(mockResponse);
    });

    const req = httpMock.expectOne(expectedUrl);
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
      partyIds: ['party-1'],
    };
    const expectedUrl = `${environment.apiUrl}/candidate`;

    service.updateCandidateProfile(mockDto).subscribe((res) => {
      expect(res).toEqual(mockDto);
    });

    const req = httpMock.expectOne(expectedUrl);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(mockDto);
    req.flush(mockDto);
  });

  it('should send a DELETE request to remove a profile', () => {
    const mockResponse = { message: 'Profile deleted successfully.' };
    const expectedUrl = `${environment.apiUrl}/candidate`;

    service.deleteCandidateProfile().subscribe((res) => {
      expect(res).toEqual(mockResponse);
    });

    const req = httpMock.expectOne(expectedUrl);
    expect(req.request.method).toBe('DELETE');
    req.flush(mockResponse);
  });

  it('should send a GET request to get profile', () => {
    const mockResponse: CandidateDto = {
      firstName: 'John',
      lastName: 'Doe',
      agenda: 'Test agenda',
      partyIds: [],
      id: '123',
    };
    const expectedUrl = `${environment.apiUrl}/candidate`;

    service.getMyCandidateProfile().subscribe((profile) => {
      expect(profile).toEqual(mockResponse);
    });

    const req = httpMock.expectOne(expectedUrl);
    expect(req.request.method).toBe('GET');
    req.flush(mockResponse);
  });

  it('should send a GET request to check candidacy', () => {
    const mockResponse = { isCandidate: true };
    const expectedUrl = `${environment.apiUrl}/candidate/isCandidate`;

    service.checkCandidacy().subscribe((isCandidate) => {
      expect(isCandidate).toBe(true);
    });

    const req = httpMock.expectOne(expectedUrl);
    expect(req.request.method).toBe('GET');
    req.flush(mockResponse);
  });

  it('should send a GET request to fetch all candidates', () => {
    const mockCandidates: CandidateDto[] = [
      {
        id: 'cand-1',
        firstName: 'Ada',
        lastName: 'Lovelace',
        agenda: 'Science and education reform',
        partyIds: [],
      },
    ];
    const expectedUrl = `${environment.apiUrl}/candidate/all`;

    service.getAllCandidates().subscribe((candidates) => {
      expect(candidates).toEqual(mockCandidates);
    });

    const req = httpMock.expectOne(expectedUrl);
    expect(req.request.method).toBe('GET');
    req.flush(mockCandidates);
  });
});
