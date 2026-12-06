import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { environment } from '../../../../environments/environment';
import { map, Observable } from 'rxjs';
import { CreateCandidateDto } from '../../../shared/dtos/create-candidacy-dto';
import { CandidateDto } from '../../../shared/dtos/candidacy-dto';
import { CandidateFilterDto } from '../../../shared/dtos/candidate-filter-dto';

@Injectable({
  providedIn: 'root',
})
export class CandidateService {
  private http = inject(HttpClient);
  private backendUrl = `${environment.apiUrl}/candidate`;

  createCandidateProfile(dto: CreateCandidateDto): Observable<any> {
    return this.http.post(this.backendUrl, dto);
  }

  updateCandidateProfile(dto: CandidateDto): Observable<any> {
    return this.http.put(this.backendUrl, dto);
  }

  deleteCandidateProfile(): Observable<any> {
    return this.http.delete(this.backendUrl);
  }

  getMyCandidateProfile(): Observable<CandidateDto> {
    return this.http.get<CandidateDto>(this.backendUrl);
  }

  getCandidateById(id: string): Observable<CandidateDto> {
    return this.http.get<CandidateDto>(`${this.backendUrl}/${id}`);
  }

  getBeliefPool(): Observable<string[]> {
    return this.http.get<string[]>(`${this.backendUrl}/beliefs`);
  }

  checkCandidacy(): Observable<boolean> {
    return this.http
      .get<{ isCandidate: boolean }>(`${this.backendUrl}/isCandidate`)
      .pipe(map((response) => response.isCandidate));
  }

  getAllCandidates(filter?: CandidateFilterDto): Observable<CandidateDto[]> {
    let params = new HttpParams();

    if (filter?.q?.trim()) {
      params = params.set('q', filter.q.trim());
    }
    if (filter?.beliefs?.length) {
      for (const belief of filter.beliefs) {
        if (belief.trim()) {
          params = params.append('beliefs', belief.trim());
        }
      }
    }
    if (filter?.electionId) {
      params = params.set('electionId', filter.electionId);
    }
    if (filter?.scope) {
      params = params.set('scope', filter.scope);
    }
    if (filter?.position) {
      params = params.set('position', filter.position);
    }
    if (filter?.partyId) {
      params = params.set('partyId', filter.partyId);
    }

    return params.keys().length > 0
      ? this.http.get<CandidateDto[]>(`${this.backendUrl}/all`, { params })
      : this.http.get<CandidateDto[]>(`${this.backendUrl}/all`);
  }
}
