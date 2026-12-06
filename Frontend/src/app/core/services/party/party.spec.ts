import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { PartyService } from './party.service';
import { environment } from '../../../../environments/environment';
import { PartyDto } from '../../../shared/dtos/party-dto';

describe('PartyService', () => {
  let service: PartyService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(PartyService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create a party via POST and fetch all parties via GET', () => {
    const mockDto = {
      name: 'Forward Party',
      description: 'This is a valid twenty character description.',
    };
    const mockResponse: PartyDto = { id: '123-abc', ...mockDto };

    service.createParty(mockDto).subscribe((res) => expect(res).toEqual(mockResponse));
    const postReq = httpMock.expectOne(`${environment.apiUrl}/party`);
    expect(postReq.request.method).toBe('POST');
    expect(postReq.request.body).toEqual(mockDto);
    postReq.flush(mockResponse);

    service.getAllParties().subscribe((res) => expect(res).toEqual([mockResponse]));
    const getReq = httpMock.expectOne(`${environment.apiUrl}/party`);
    expect(getReq.request.method).toBe('GET');
    getReq.flush([mockResponse]);
  });
});
