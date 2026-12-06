import { Component, inject, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, forkJoin, of } from 'rxjs';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { CandidateService } from '../../../core/services/candidate/candidate.service';
import { PromiseService } from '../../../core/services/promise/promise.service';
import { CandidateDto } from '../../../shared/dtos/candidacy-dto';
import {
  CandidateScorecardDto,
  PROMISE_STATUSES,
  PromiseStatus,
} from '../../../shared/dtos/promise-dto';
import { COMMON_BELIEFS } from '../../../shared/constants/civic-catalog';
import { IconComponent } from '../../../shared/components/icon/icon';

@Component({
  selector: 'app-candidate-detail',
  standalone: true,
  imports: [ReactiveFormsModule, DatePipe, TranslatePipe, IconComponent],
  templateUrl: './candidate-detail.html',
  styleUrls: ['./candidate-detail.scss'],
})
export class CandidateDetailComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private fb = inject(FormBuilder);
  private translate = inject(TranslateService);
  private candidateService = inject(CandidateService);
  private promiseService = inject(PromiseService);

  readonly promiseStatuses = PROMISE_STATUSES;
  readonly topicOptions = COMMON_BELIEFS;

  candidate = signal<CandidateDto | null>(null);
  scorecard = signal<CandidateScorecardDto | null>(null);
  isOwner = signal(false);
  isLoading = signal(true);
  notFound = signal(false);

  showAddPromise = signal(false);
  editingPromiseId = signal<string | null>(null);
  isSavingPromise = signal(false);
  promiseError = signal('');

  promiseForm = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(120)]],
    details: ['', [Validators.required, Validators.minLength(15), Validators.maxLength(600)]],
    topic: ['Education', [Validators.required]],
    electionId: [''],
    targetDate: [''],
  });

  statusForm = this.fb.nonNullable.group({
    newStatus: ['InProgress' as PromiseStatus, [Validators.required]],
    rationale: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(500)]],
    evidenceUrl: [''],
  });

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.notFound.set(true);
      this.isLoading.set(false);
      return;
    }

    forkJoin({
      candidate: this.candidateService.getCandidateById(id),
      scorecard: this.promiseService.getCandidateScorecard(id).pipe(catchError(() => of(null))),
      myProfile: this.candidateService.getMyCandidateProfile().pipe(catchError(() => of(null))),
    }).subscribe({
      next: ({ candidate, scorecard, myProfile }) => {
        this.candidate.set(candidate);
        this.scorecard.set(scorecard);
        this.isOwner.set(!!myProfile && myProfile.id === candidate.id);
        this.isLoading.set(false);
      },
      error: () => {
        this.notFound.set(true);
        this.isLoading.set(false);
      },
    });
  }

  refreshScorecard(): void {
    const id = this.candidate()?.id;
    if (!id) return;
    this.promiseService
      .getCandidateScorecard(id)
      .pipe(catchError(() => of(null)))
      .subscribe((data) => this.scorecard.set(data));
  }

  toggleAddPromise(): void {
    this.showAddPromise.update((v) => !v);
    this.promiseError.set('');
  }

  submitPromise(): void {
    if (this.promiseForm.invalid) {
      this.promiseForm.markAllAsTouched();
      return;
    }

    this.isSavingPromise.set(true);
    this.promiseError.set('');
    const raw = this.promiseForm.getRawValue();

    this.promiseService
      .createPromise({
        title: raw.title,
        details: raw.details,
        topic: raw.topic,
        electionId: raw.electionId || undefined,
        targetDate: raw.targetDate || undefined,
      })
      .subscribe({
        next: () => {
          this.isSavingPromise.set(false);
          this.showAddPromise.set(false);
          this.promiseForm.reset({
            title: '',
            details: '',
            topic: 'Education',
            electionId: '',
            targetDate: '',
          });
          this.refreshScorecard();
        },
        error: (err) => {
          this.promiseError.set(
            err.error?.message || this.translate.instant('PROMISE.MESSAGES.ERROR'),
          );
          this.isSavingPromise.set(false);
        },
      });
  }

  openStatusEditor(promiseId: string, currentStatus: string): void {
    this.editingPromiseId.set(this.editingPromiseId() === promiseId ? null : promiseId);
    this.promiseError.set('');
    const nextDefault: PromiseStatus = currentStatus === 'Proposed' ? 'InProgress' : 'Fulfilled';
    this.statusForm.reset({
      newStatus: nextDefault,
      rationale: '',
      evidenceUrl: '',
    });
  }

  submitStatusUpdate(promiseId: string): void {
    if (this.statusForm.invalid) {
      this.statusForm.markAllAsTouched();
      return;
    }

    this.isSavingPromise.set(true);
    this.promiseError.set('');
    const raw = this.statusForm.getRawValue();

    this.promiseService
      .updatePromiseStatus(promiseId, {
        newStatus: raw.newStatus,
        rationale: raw.rationale,
        evidenceUrl: raw.evidenceUrl || undefined,
      })
      .subscribe({
        next: () => {
          this.isSavingPromise.set(false);
          this.editingPromiseId.set(null);
          this.refreshScorecard();
        },
        error: (err) => {
          this.promiseError.set(
            err.error?.message || this.translate.instant('PROMISE.MESSAGES.ERROR'),
          );
          this.isSavingPromise.set(false);
        },
      });
  }

  goBack(): void {
    this.router.navigate(['/dashboard']);
  }
}
