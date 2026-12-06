import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { catchError, forkJoin, of } from 'rxjs';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { NewsService } from '../../../core/services/news/news.service';
import {
  AccountabilityScoreboardDto,
  NEWS_ITEM_TYPES,
  NewsFilterDto,
  NewsItemDto,
  ReactionType,
} from '../../../shared/dtos/news-dto';
import { ELECTION_SCOPES } from '../../../shared/dtos/election-dto';

const LOCATION_STORAGE_KEY = 'goodvote_news_location';

interface SavedLocation {
  scope: string;
  country: string;
  region: string;
  city: string;
}

@Component({
  selector: 'app-news-page',
  standalone: true,
  imports: [FormsModule, RouterLink, DatePipe, TranslatePipe],
  templateUrl: './news-page.html',
  styleUrls: ['./news-page.scss'],
})
export class NewsPageComponent implements OnInit {
  private newsService = inject(NewsService);
  private translate = inject(TranslateService);

  readonly scopes = ELECTION_SCOPES;
  readonly newsTypes = NEWS_ITEM_TYPES;

  newsItems = signal<NewsItemDto[]>([]);
  scoreboard = signal<AccountabilityScoreboardDto>({ candidates: [], parties: [] });

  isLoading = signal(true);
  reactionMessage = signal('');

  // Changeable Location Filter
  locationScope = signal('');
  locationCountry = signal('');
  locationRegion = signal('');
  locationCity = signal('');

  // Feed category filters
  selectedType = signal('');
  promiseRelevantOnly = signal(false);

  hasLocationFilter = computed(
    () =>
      !!this.locationScope() ||
      !!this.locationCountry().trim() ||
      !!this.locationRegion().trim() ||
      !!this.locationCity().trim(),
  );

  activeLocationSummary = computed(() => {
    const parts = [
      this.locationCity().trim(),
      this.locationRegion().trim(),
      this.locationCountry().trim(),
      this.locationScope(),
    ].filter(Boolean);
    return parts.join(' · ');
  });

  ngOnInit(): void {
    this.restoreLocation();
    this.loadFeedAndScores();
  }

  loadFeedAndScores(): void {
    this.isLoading.set(true);
    const filter = this.buildFilter();

    forkJoin({
      news: this.newsService.getNews(filter).pipe(catchError(() => of([] as NewsItemDto[]))),
      scores: this.newsService
        .getScoreboard()
        .pipe(catchError(() => of<AccountabilityScoreboardDto>({ candidates: [], parties: [] }))),
    }).subscribe(({ news, scores }) => {
      this.newsItems.set(news);
      this.scoreboard.set(scores);
      this.isLoading.set(false);
    });
  }

  buildFilter(): NewsFilterDto | undefined {
    const filter: NewsFilterDto = {};

    if (this.locationScope()) filter.scope = this.locationScope();
    if (this.locationCountry().trim()) filter.country = this.locationCountry().trim();
    if (this.locationRegion().trim()) filter.region = this.locationRegion().trim();
    if (this.locationCity().trim()) filter.city = this.locationCity().trim();
    if (this.selectedType()) filter.type = this.selectedType();
    if (this.promiseRelevantOnly()) filter.promiseRelevantOnly = true;

    return Object.keys(filter).length > 0 ? filter : undefined;
  }

  applyLocation(): void {
    this.saveLocation();
    this.loadFeedAndScores();
  }

  clearLocation(): void {
    this.locationScope.set('');
    this.locationCountry.set('');
    this.locationRegion.set('');
    this.locationCity.set('');
    this.saveLocation();
    this.loadFeedAndScores();
  }

  selectType(type: string): void {
    this.selectedType.set(type);
    this.loadFeedAndScores();
  }

  togglePromiseRelevantOnly(): void {
    this.promiseRelevantOnly.update((v) => !v);
    this.loadFeedAndScores();
  }

  reactToItem(itemId: string, reaction: ReactionType): void {
    this.reactionMessage.set('');
    this.newsService.reactToNewsItem(itemId, reaction).subscribe({
      next: () => {
        this.loadFeedAndScores();
      },
      error: (err) => {
        this.reactionMessage.set(
          err.error?.message || this.translate.instant('NEWS.MESSAGES.REACTION_ERROR'),
        );
      },
    });
  }

  formatLocation(item: NewsItemDto): string {
    return [item.city, item.region, item.country, item.scope].filter(Boolean).join(' · ');
  }

  private saveLocation(): void {
    try {
      const payload: SavedLocation = {
        scope: this.locationScope(),
        country: this.locationCountry().trim(),
        region: this.locationRegion().trim(),
        city: this.locationCity().trim(),
      };
      localStorage.setItem(LOCATION_STORAGE_KEY, JSON.stringify(payload));
    } catch {
      // Ignore storage errors
    }
  }

  private restoreLocation(): void {
    try {
      const saved = localStorage.getItem(LOCATION_STORAGE_KEY);
      if (!saved) return;
      const parsed = JSON.parse(saved) as Partial<SavedLocation>;
      if (parsed.scope) this.locationScope.set(parsed.scope);
      if (parsed.country) this.locationCountry.set(parsed.country);
      if (parsed.region) this.locationRegion.set(parsed.region);
      if (parsed.city) this.locationCity.set(parsed.city);
    } catch {
      // Ignore malformed location
    }
  }
}
