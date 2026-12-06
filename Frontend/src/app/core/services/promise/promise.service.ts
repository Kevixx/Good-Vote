import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  CandidatePromiseDto,
  CandidateScorecardDto,
  CreatePromiseDto,
  UpdatePromiseStatusDto,
} from '../../../shared/dtos/promise-dto';

@Injectable({
  providedIn: 'root',
})
export class PromiseService {
  private http = inject(HttpClient);
  private backendUrl = `${environment.apiUrl}/promise`;

  getCandidateScorecard(candidateId: string): Observable<CandidateScorecardDto> {
    return this.http.get<CandidateScorecardDto>(`${this.backendUrl}/candidate/${candidateId}`);
  }

  getMyPromises(): Observable<CandidatePromiseDto[]> {
    return this.http.get<CandidatePromiseDto[]>(`${this.backendUrl}/mine`);
  }

  createPromise(dto: CreatePromiseDto): Observable<CandidatePromiseDto> {
    return this.http.post<CandidatePromiseDto>(this.backendUrl, dto);
  }

  updatePromiseStatus(
    promiseId: string,
    dto: UpdatePromiseStatusDto,
  ): Observable<CandidatePromiseDto> {
    return this.http.put<CandidatePromiseDto>(`${this.backendUrl}/${promiseId}/status`, dto);
  }
}
