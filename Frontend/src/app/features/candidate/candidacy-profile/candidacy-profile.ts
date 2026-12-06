import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { catchError, forkJoin, of } from 'rxjs';
import { CandidateService } from '../../../core/services/candidate/candidate.service';
import { PartyService } from '../../../core/services/party/party.service';
import { ElectionService } from '../../../core/services/election/election.service';
import { IconComponent } from '../../../shared/components/icon/icon';
import { CandidateDto } from '../../../shared/dtos/candidacy-dto';
import { PartyDto } from '../../../shared/dtos/party-dto';
import {
  COMMON_BELIEFS,
  COMMON_POSITIONS,
  ElectionDto,
} from '../../../shared/dtos/election-dto';
import { CandidateElectionDto } from '../../../shared/dtos/candidate-election-dto';

@Component({
  selector: 'app-candidacy-profile',
  standalone: true,
  imports: [ReactiveFormsModule, FormsModule, TranslatePipe, IconComponent],
  templateUrl: './candidacy-profile.html',
  styleUrls: ['./candidacy-profile.scss'],
})
export class CandidacyProfileComponent implements OnInit {
  private fb = inject(FormBuilder);
  private router = inject(Router);
  private translate = inject(TranslateService);
  private candidateService = inject(CandidateService);
  private partyService = inject(PartyService);
  private electionService = inject(ElectionService);

  availableBeliefs = signal<string[]>([...COMMON_BELIEFS]);
  customBelief = '';

  pageReady = signal(false);
  isLoading = signal(false);
  errorMessage = signal('');
  candidacyExists = signal(false);

  availableParties = signal<PartyDto[]>([]);
  availableElections = signal<ElectionDto[]>([]);
  selectedElections = signal<CandidateElectionDto[]>([]);

  selectedElectionId = signal('');
  selectedPosition = signal('');

  availablePositionsForElection = computed(() => {
    const election = this.availableElections().find((e) => e.id === this.selectedElectionId());
    if (election && election.positions.length > 0) {
      return election.positions;
    }
    return COMMON_POSITIONS;
  });

  private candidate: CandidateDto | null = null;

  profileForm = this.fb.nonNullable.group({
    firstName: ['', [Validators.required, Validators.maxLength(50)]],
    lastName: ['', [Validators.required, Validators.maxLength(50)]],
    bio: ['', [Validators.minLength(20), Validators.maxLength(500)]],
    linkedInUrl: ['', [Validators.maxLength(200)]],
    agenda: ['', [Validators.required, Validators.minLength(20), Validators.maxLength(500)]],
    keyWords: [[] as string[], [Validators.maxLength(20)]],
    beliefs: [[] as string[]],
    partyIds: [[] as string[]],
  });

  ngOnInit(): void {
    forkJoin({
      profile: this.candidateService.getMyCandidateProfile(),
      beliefPool: this.candidateService
        .getBeliefPool()
        .pipe(catchError(() => of([...COMMON_BELIEFS]))),
      parties: this.partyService.getAllParties().pipe(catchError(() => of([] as PartyDto[]))),
      elections: this.electionService
        .getAllElections()
        .pipe(catchError(() => of([] as ElectionDto[]))),
    }).subscribe({
      next: ({ profile, beliefPool, parties, elections }) => {
        this.availableParties.set(parties);
        this.availableElections.set(elections);

        const mergedPool = this.mergeBeliefs(beliefPool, profile?.beliefs ?? []);
        this.availableBeliefs.set(mergedPool);

        if (profile) {
          this.candidate = profile;
          this.profileForm.patchValue({
            ...profile,
            bio: profile.bio ?? '',
            linkedInUrl: profile.linkedInUrl ?? '',
            beliefs: profile.beliefs ?? [],
            keyWords: profile.keyWords ?? [],
            partyIds: profile.partyIds ?? [],
          });
          this.selectedElections.set(profile.elections ?? []);
          this.candidacyExists.set(true);
        } else {
          this.candidacyExists.set(false);
        }

        this.pageReady.set(true);
      },
      error: () => {
        this.errorMessage.set(this.translate.instant('CANDIDATE.CANDIDACY.MESSAGES.GENERIC_ERROR'));
        this.pageReady.set(true);
      },
    });
  }

  isFieldInvalid(fieldName: string, errorType: string): boolean {
    const control = this.profileForm.get(fieldName);
    return !!control && control.hasError(errorType) && (control.touched || control.dirty);
  }

  toggleBelief(belief: string): void {
    const current = this.profileForm.controls.beliefs.value;
    const updated = current.includes(belief)
      ? current.filter((b) => b !== belief)
      : [...current, belief];
    this.profileForm.controls.beliefs.setValue(updated);
    this.profileForm.controls.beliefs.markAsDirty();
  }

  addCustomBelief(): void {
    const trimmed = this.customBelief.trim();
    if (!trimmed) return;

    const existing = this.availableBeliefs().find(
      (b) => b.toLowerCase() === trimmed.toLowerCase(),
    );
    const canonical = existing ?? trimmed;

    if (!existing) {
      this.availableBeliefs.update((pool) =>
        [...pool, canonical].sort((a, b) => a.localeCompare(b)),
      );
    }

    const current = this.profileForm.controls.beliefs.value;
    if (!current.some((b) => b.toLowerCase() === canonical.toLowerCase())) {
      this.profileForm.controls.beliefs.setValue([...current, canonical]);
      this.profileForm.controls.beliefs.markAsDirty();
    }

    this.customBelief = '';
  }

  private mergeBeliefs(pool: string[], profileBeliefs: string[]): string[] {
    const seen = new Map<string, string>();
    for (const item of [...COMMON_BELIEFS, ...pool, ...profileBeliefs]) {
      const trimmed = item.trim();
      if (trimmed && !seen.has(trimmed.toLowerCase())) {
        seen.set(trimmed.toLowerCase(), trimmed);
      }
    }
    return Array.from(seen.values()).sort((a, b) => a.localeCompare(b));
  }

  toggleParty(partyId: string): void {
    const current = this.profileForm.controls.partyIds.value;
    const updated = current.includes(partyId)
      ? current.filter((id) => id !== partyId)
      : [...current, partyId];
    this.profileForm.controls.partyIds.setValue(updated);
    this.profileForm.controls.partyIds.markAsDirty();
  }

  onElectionSelected(electionId: string): void {
    this.selectedElectionId.set(electionId);
    const positions = this.availablePositionsForElection();
    this.selectedPosition.set(positions[0] ?? '');
  }

  addElectionRegistration(): void {
    const electionId = this.selectedElectionId();
    const position = this.selectedPosition().trim();
    if (!electionId || !position) return;

    const alreadyAdded = this.selectedElections().some(
      (e) => e.electionId === electionId && e.position.toLowerCase() === position.toLowerCase(),
    );
    if (alreadyAdded) return;

    const election = this.availableElections().find((e) => e.id === electionId);
    this.selectedElections.update((current) => [
      ...current,
      {
        electionId,
        electionTitle: election?.title ?? '',
        electionScope: election?.scope ?? '',
        position,
      },
    ]);
  }

  removeElectionRegistration(electionId: string, position: string): void {
    this.selectedElections.update((current) =>
      current.filter((e) => !(e.electionId === electionId && e.position === position)),
    );
  }

  noChangesMade(): boolean {
    return (
      this.candidacyExists() &&
      this.profileForm.controls.firstName.value === this.candidate?.firstName &&
      this.profileForm.controls.lastName.value === this.candidate?.lastName &&
      this.profileForm.controls.bio.value === this.candidate?.bio &&
      this.profileForm.controls.linkedInUrl.value === this.candidate?.linkedInUrl &&
      this.profileForm.controls.agenda.value === this.candidate?.agenda &&
      JSON.stringify(this.profileForm.controls.keyWords.value) ===
        JSON.stringify(this.candidate?.keyWords ?? []) &&
      JSON.stringify(this.profileForm.controls.beliefs.value) ===
        JSON.stringify(this.candidate?.beliefs ?? []) &&
      JSON.stringify(this.profileForm.controls.partyIds.value) ===
        JSON.stringify(this.candidate?.partyIds ?? []) &&
      JSON.stringify(
        this.selectedElections().map((e) => ({ electionId: e.electionId, position: e.position })),
      ) ===
        JSON.stringify(
          (this.candidate?.elections ?? []).map((e) => ({
            electionId: e.electionId,
            position: e.position,
          })),
        )
    );
  }

  onSubmit() {
    if (this.profileForm.invalid) {
      this.profileForm.markAllAsTouched();
      return;
    }

    this.isLoading.set(true);
    this.errorMessage.set('');

    const formValues = this.profileForm.getRawValue();
    this.profileForm.disable();

    const electionPayload = this.selectedElections().map((e) => ({
      electionId: e.electionId,
      position: e.position,
    }));

    const request$ = this.candidacyExists()
      ? this.candidateService.updateCandidateProfile({
          ...formValues,
          id: this.candidate?.id || '',
          elections: this.selectedElections(),
        })
      : this.candidateService.createCandidateProfile({
          ...formValues,
          elections: electionPayload,
        });

    request$.subscribe({
      next: () => {
        this.isLoading.set(false);
        this.router.navigate(['/dashboard']);
      },
      error: (err) => {
        this.errorMessage.set(
          err.error?.message ||
            this.translate.instant('CANDIDATE.CANDIDACY.MESSAGES.GENERIC_ERROR'),
        );
        this.isLoading.set(false);
        this.profileForm.enable();
      },
    });
  }

  onDelete() {
    if (!confirm(this.translate.instant('CANDIDATE.CANDIDACY.MESSAGES.CONFIRM_DELETE'))) {
      return;
    }

    this.isLoading.set(true);
    this.errorMessage.set('');
    this.profileForm.disable();

    this.candidateService.deleteCandidateProfile().subscribe({
      next: () => {
        this.isLoading.set(false);
        this.router.navigate(['/dashboard']);
      },
      error: (err) => {
        this.errorMessage.set(
          err.error?.message ||
            this.translate.instant('CANDIDATE.CANDIDACY.MESSAGES.GENERIC_ERROR'),
        );
        this.isLoading.set(false);
        this.profileForm.enable();
      },
    });
  }

  onClose() {
    this.router.navigate(['/dashboard']);
  }
}
