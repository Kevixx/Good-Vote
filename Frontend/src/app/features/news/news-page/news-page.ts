import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { catchError, forkJoin, of } from 'rxjs';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { NewsService } from '../../../core/services/news/news.service';
import { CandidateService } from '../../../core/services/candidate/candidate.service';
import { ElectionService } from '../../../core/services/election/election.service';
import {
  ACTION_OUTCOMES,
  AccountabilityScoreboardDto,
  ActionOutcome,
  AttachPoliticianToLawDto,
  LAW_ATTACHMENT_ROLES,
  LawAttachmentRole,
  NEWS_ITEM_TYPES,
  NewsFilterDto,
  NewsItemDto,
  NewsItemType,
  ReactionType,
} from '../../../shared/dtos/news-dto';
import { ELECTION_SCOPES, ElectionDto, ElectionScope } from '../../../shared/dtos/election-dto';
import { CandidateDto } from '../../../shared/dtos/candidacy-dto';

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
  imports: [FormsModule, ReactiveFormsModule, RouterLink, DatePipe, TranslatePipe],
  templateUrl: './news-page.html',
  styleUrls: ['./news-page.scss'],
})
export class NewsPageComponent implements OnInit {
  private newsService = inject(NewsService);
  private candidateService = inject(CandidateService);
  private electionService = inject(ElectionService);
  private fb = inject(FormBuilder);
  private translate = inject(TranslateService);

  readonly scopes = ELECTION_SCOPES;
  readonly newsTypes = NEWS_ITEM_TYPES;
  readonly outcomes = ACTION_OUTCOMES;
  readonly lawRoles = LAW_ATTACHMENT_ROLES;

  newsItems = signal<NewsItemDto[]>([]);
  scoreboard = signal<AccountabilityScoreboardDto>({ candidates: [], parties: [] });
  candidates = signal<CandidateDto[]>([]);
  elections = signal<ElectionDto[]>([]);

  isLoading = signal(true);
  isSubmitting = signal(false);
  isSummarizing = signal(false);
  showComposer = signal(false);
  errorMessage = signal('');
  reactionMessage = signal('');

  // Changeable Location Filter
  locationScope = signal('');
  locationCountry = signal('');
  locationRegion = signal('');
  locationCity = signal('');

  // Feed category filters
  selectedType = signal('');
  promiseRelevantOnly = signal(false);

  // Law multi-politician attachments builder
  lawAttachments = signal<AttachPoliticianToLawDto[]>([]);
  attachCandidateId = signal('');
  attachRole = signal<LawAttachmentRole>('Sponsored');
  attachOutcome = signal<ActionOutcome>('Positive');
  attachPromiseMatch = signal(false);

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

  composerForm = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(120)]],
    summary: ['', [Validators.required, Validators.minLength(15), Validators.maxLength(600)]],
    type: ['PoliticalAction' as NewsItemType, [Validators.required]],
    outcome: ['Positive' as ActionOutcome, [Validators.required]],
    scope: ['National' as ElectionScope, [Validators.required]],
    country: [''],
    region: [''],
    city: [''],
    candidateProfileId: [''],
    electionId: [''],
    isRelevantToPromise: [false],
    promiseReference: [''],
    sourceUrl: [''],
    lawDocumentText: [''],
    aiSummary: [''],
  });

  ngOnInit(): void {
    this.restoreLocation();

    forkJoin({
      candidates: this.candidateService
        .getAllCandidates()
        .pipe(catchError(() => of([] as CandidateDto[]))),
      elections: this.electionService
        .getAllElections()
        .pipe(catchError(() => of([] as ElectionDto[]))),
    }).subscribe(({ candidates, elections }) => {
      this.candidates.set(candidates);
      this.elections.set(elections);
    });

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

  toggleComposer(): void {
    this.showComposer.update((v) => !v);
    this.errorMessage.set('');
  }

  addLawAttachment(): void {
    const candidateId = this.attachCandidateId();
    if (!candidateId) return;
    if (this.lawAttachments().some((a) => a.candidateProfileId === candidateId)) return;

    this.lawAttachments.update((list) => [
      ...list,
      {
        candidateProfileId: candidateId,
        role: this.attachRole(),
        outcome: this.attachOutcome(),
        isRelevantToPromise: this.attachPromiseMatch(),
      },
    ]);
    this.attachCandidateId.set('');
    this.attachPromiseMatch.set(false);
  }

  removeLawAttachment(candidateId: string): void {
    this.lawAttachments.update((list) => list.filter((a) => a.candidateProfileId !== candidateId));
  }

  getCandidateName(candidateId: string): string {
    const found = this.candidates().find((c) => c.id === candidateId);
    return found ? `${found.firstName} ${found.lastName}` : candidateId;
  }

  summarizeWithAi(): void {
    const { title, lawDocumentText } = this.composerForm.getRawValue();
    if (!lawDocumentText || lawDocumentText.trim().length < 20) {
      this.errorMessage.set(this.translate.instant('NEWS.MESSAGES.LAW_TEXT_SHORT'));
      return;
    }

    this.isSummarizing.set(true);
    this.errorMessage.set('');

    this.newsService
      .summarizeLaw({ title: title || 'Law / Reform', documentText: lawDocumentText })
      .subscribe({
        next: (result) => {
          const bullets =
            result.keyImpacts.length > 0
              ? `\n• ${result.keyImpacts.join('\n• ')}`
              : '';
          const fullSummary = `${result.plainLanguageSummary}${bullets}`;
          this.composerForm.controls.aiSummary.setValue(fullSummary);
          if (!this.composerForm.controls.summary.value.trim()) {
            this.composerForm.controls.summary.setValue(result.plainLanguageSummary);
          }
          this.isSummarizing.set(false);
        },
        error: (err) => {
          this.errorMessage.set(
            err.error?.message || this.translate.instant('NEWS.MESSAGES.SUMMARY_ERROR'),
          );
          this.isSummarizing.set(false);
        },
      });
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

  previewPoints(): number {
    const { type, outcome, candidateProfileId, isRelevantToPromise } =
      this.composerForm.getRawValue();
    if (type === 'ElectionAnnouncement' || type === 'LawOrReform') {
      return 0;
    }
    if (!candidateProfileId || outcome === 'Neutral') {
      return 0;
    }

    const base = type === 'PromiseUpdate' ? 6 : 5;
    const signed = outcome === 'Negative' ? -base : base;
    const multiplier = isRelevantToPromise || type === 'PromiseUpdate' ? 2 : 1;
    return signed * multiplier;
  }

  onPublish(): void {
    if (this.composerForm.invalid) {
      this.composerForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    const raw = this.composerForm.getRawValue();

    this.newsService
      .createNewsItem({
        title: raw.title,
        summary: raw.summary,
        type: raw.type,
        outcome: raw.outcome,
        scope: raw.scope,
        country: raw.country || undefined,
        region: raw.region || undefined,
        city: raw.city || undefined,
        candidateProfileId: raw.candidateProfileId || undefined,
        electionId: raw.electionId || undefined,
        isRelevantToPromise: raw.isRelevantToPromise || raw.type === 'PromiseUpdate',
        promiseReference: raw.promiseReference || undefined,
        sourceUrl: raw.sourceUrl || undefined,
        lawDocumentText: raw.lawDocumentText || undefined,
        aiSummary: raw.aiSummary || undefined,
        politicianAttachments: raw.type === 'LawOrReform' ? this.lawAttachments() : [],
      })
      .subscribe({
        next: () => {
          this.isSubmitting.set(false);
          this.showComposer.set(false);
          this.lawAttachments.set([]);
          this.composerForm.reset({
            title: '',
            summary: '',
            type: 'PoliticalAction',
            outcome: 'Positive',
            scope: 'National',
            country: '',
            region: '',
            city: '',
            candidateProfileId: '',
            electionId: '',
            isRelevantToPromise: false,
            promiseReference: '',
            sourceUrl: '',
            lawDocumentText: '',
            aiSummary: '',
          });
          this.loadFeedAndScores();
        },
        error: (err) => {
          this.errorMessage.set(
            err.error?.message || this.translate.instant('NEWS.MESSAGES.PUBLISH_ERROR'),
          );
          this.isSubmitting.set(false);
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
