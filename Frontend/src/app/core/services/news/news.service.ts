import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  AccountabilityScoreboardDto,
  CreateNewsItemDto,
  LawSummaryDto,
  NewsFilterDto,
  NewsItemDto,
  ReactionType,
  SummarizeLawRequestDto,
} from '../../../shared/dtos/news-dto';

@Injectable({
  providedIn: 'root',
})
export class NewsService {
  private http = inject(HttpClient);
  private backendUrl = `${environment.apiUrl}/news`;

  getNews(filter?: NewsFilterDto): Observable<NewsItemDto[]> {
    let params = new HttpParams();

    if (filter?.scope?.trim()) params = params.set('scope', filter.scope.trim());
    if (filter?.country?.trim()) params = params.set('country', filter.country.trim());
    if (filter?.region?.trim()) params = params.set('region', filter.region.trim());
    if (filter?.city?.trim()) params = params.set('city', filter.city.trim());
    if (filter?.type?.trim()) params = params.set('type', filter.type.trim());
    if (filter?.candidateId) params = params.set('candidateId', filter.candidateId);
    if (filter?.electionId) params = params.set('electionId', filter.electionId);
    if (filter?.promiseRelevantOnly) params = params.set('promiseRelevantOnly', 'true');

    return params.keys().length > 0
      ? this.http.get<NewsItemDto[]>(this.backendUrl, { params })
      : this.http.get<NewsItemDto[]>(this.backendUrl);
  }

  getScoreboard(): Observable<AccountabilityScoreboardDto> {
    return this.http.get<AccountabilityScoreboardDto>(`${this.backendUrl}/scores`);
  }

  createNewsItem(dto: CreateNewsItemDto): Observable<NewsItemDto> {
    return this.http.post<NewsItemDto>(this.backendUrl, dto);
  }

  reactToNewsItem(newsItemId: string, reactionType: ReactionType): Observable<NewsItemDto> {
    return this.http.post<NewsItemDto>(`${this.backendUrl}/${newsItemId}/react`, { reactionType });
  }

  summarizeLaw(dto: SummarizeLawRequestDto): Observable<LawSummaryDto> {
    return this.http.post<LawSummaryDto>(`${this.backendUrl}/summarize-law`, dto);
  }
}
