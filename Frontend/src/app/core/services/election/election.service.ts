import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { environment } from '../../../../environments/environment';
import { Observable } from 'rxjs';
import { CreateElectionDto } from '../../../shared/dtos/create-election-dto';
import { ElectionDto } from '../../../shared/dtos/election-dto';

@Injectable({
  providedIn: 'root',
})
export class ElectionService {
  private http = inject(HttpClient);
  private backendUrl = `${environment.apiUrl}/election`;

  createElection(dto: CreateElectionDto): Observable<ElectionDto> {
    return this.http.post<ElectionDto>(this.backendUrl, dto);
  }

  getAllElections(scope?: string, country?: string): Observable<ElectionDto[]> {
    let params = new HttpParams();
    if (scope?.trim()) {
      params = params.set('scope', scope.trim());
    }
    if (country?.trim()) {
      params = params.set('country', country.trim());
    }

    return params.keys().length > 0
      ? this.http.get<ElectionDto[]>(this.backendUrl, { params })
      : this.http.get<ElectionDto[]>(this.backendUrl);
  }

  getElectionById(id: string): Observable<ElectionDto> {
    return this.http.get<ElectionDto>(`${this.backendUrl}/${id}`);
  }
}
