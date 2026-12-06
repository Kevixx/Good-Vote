import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { catchError, forkJoin, of } from 'rxjs';
import { TranslatePipe } from '@ngx-translate/core';
import { CandidateService } from '../../../core/services/candidate/candidate.service';
import { ElectionService } from '../../../core/services/election/election.service';
import { PartyService } from '../../../core/services/party/party.service';
import { CandidateDto } from '../../../shared/dtos/candidacy-dto';
import {
  COMMON_BELIEFS,
  COMMON_POSITIONS,
  ELECTION_SCOPES,
  ElectionDto,
} from '../../../shared/dtos/election-dto';
import { PartyDto } from '../../../shared/dtos/party-dto';
import { CandidateFilterDto } from '../../../shared/dtos/candidate-filter-dto';
import { BadgesComponent } from '../../../shared/components/badges/badges';
import { TooltipComponent } from '../../../shared/components/tooltip/tooltip';

@Component({
  selector: 'app-candidate-list',
  standalone: true,
  imports: [FormsModule, TranslatePipe, BadgesComponent, TooltipComponent],
  templateUrl: './candidate-list.html',
  styleUrls: ['./candidate-list.scss'],
})
export class CandidateListComponent implements OnInit {
  private candidateService = inject(CandidateService);
  private electionService = inject(ElectionService);
  private partyService = inject(PartyService);
  private router = inject(Router);

  readonly scopes = ELECTION_SCOPES;
  beliefOptions = signal<string[]>([...COMMON_BELIEFS]);

  candidates = signal<CandidateDto[]>([]);
  elections = signal<ElectionDto[]>([]);
  parties = signal<PartyDto[]>([]);
  isLoading = signal(true);
  selectedCandidate = signal<CandidateDto | null>(null);

  // Filter signals
  searchQuery = signal('');
  selectedScope = signal('');
  selectedElectionId = signal('');
  selectedPosition = signal('');
  selectedPartyId = signal('');
  selectedBeliefs = signal<string[]>([]);

  filteredElections = computed(() => {
    const scope = this.selectedScope();
    if (!scope) return this.elections();
    return this.elections().filter((e) => e.scope.toLowerCase() === scope.toLowerCase());
  });

  availablePositions = computed(() => {
    const dynamicPositions = this.elections().flatMap((e) => e.positions ?? []);
    const merged = [...COMMON_POSITIONS, ...dynamicPositions];
    return Array.from(new Set(merged));
  });

  hasActiveFilters = computed(
    () =>
      !!this.searchQuery().trim() ||
      !!this.selectedScope() ||
      !!this.selectedElectionId() ||
      !!this.selectedPosition() ||
      !!this.selectedPartyId() ||
      this.selectedBeliefs().length > 0,
  );

  ngOnInit(): void {
    forkJoin({
      beliefs: this.candidateService
        .getBeliefPool()
        .pipe(catchError(() => of([...COMMON_BELIEFS]))),
      elections: this.electionService
        .getAllElections()
        .pipe(catchError(() => of([] as ElectionDto[]))),
      parties: this.partyService.getAllParties().pipe(catchError(() => of([] as PartyDto[]))),
    }).subscribe(({ beliefs, elections, parties }) => {
      this.beliefOptions.set(beliefs.length > 0 ? beliefs : [...COMMON_BELIEFS]);
      this.elections.set(elections);
      this.parties.set(parties);
    });

    this.fetchCandidates();
  }

  buildFilter(): CandidateFilterDto | undefined {
    if (!this.hasActiveFilters()) return undefined;

    return {
      q: this.searchQuery().trim() || undefined,
      scope: this.selectedScope() || undefined,
      electionId: this.selectedElectionId() || undefined,
      position: this.selectedPosition() || undefined,
      partyId: this.selectedPartyId() || undefined,
      beliefs: this.selectedBeliefs().length > 0 ? this.selectedBeliefs() : undefined,
    };
  }

  fetchCandidates(): void {
    this.isLoading.set(true);

    this.candidateService.getAllCandidates(this.buildFilter()).subscribe({
      next: (data: CandidateDto[]) => {
        this.candidates.set(this.shuffleUnbiased(data));
        this.isLoading.set(false);
      },
      error: (err) => {
        console.error(err);
        this.isLoading.set(false);
      },
    });
  }

  /**
   * Unbiased Fisher–Yates shuffle so candidate discovery never displays candidates
   * in alphabetical, registration, or any fixed positional order.
   */
  shuffleUnbiased(items: CandidateDto[]): CandidateDto[] {
    const copy = [...items];
    for (let i = copy.length - 1; i > 0; i--) {
      let j: number;
      if (typeof crypto !== 'undefined' && typeof crypto.getRandomValues === 'function') {
        const buf = new Uint32Array(1);
        crypto.getRandomValues(buf);
        j = buf[0] % (i + 1);
      } else {
        j = Math.floor(Math.random() * (i + 1));
      }
      [copy[i], copy[j]] = [copy[j], copy[i]];
    }
    return copy;
  }

  onScopeChange(scope: string): void {
    this.selectedScope.set(scope);
    if (
      this.selectedElectionId() &&
      !this.filteredElections().some((e) => e.id === this.selectedElectionId())
    ) {
      this.selectedElectionId.set('');
    }
    this.fetchCandidates();
  }

  onElectionChange(electionId: string): void {
    this.selectedElectionId.set(electionId);
    this.fetchCandidates();
  }

  onPositionChange(position: string): void {
    this.selectedPosition.set(position);
    this.fetchCandidates();
  }

  onPartyChange(partyId: string): void {
    this.selectedPartyId.set(partyId);
    this.fetchCandidates();
  }

  onSearchSubmit(): void {
    this.fetchCandidates();
  }

  toggleBelief(belief: string): void {
    this.selectedBeliefs.update((current) =>
      current.includes(belief) ? current.filter((b) => b !== belief) : [...current, belief],
    );
    this.fetchCandidates();
  }

  clearFilters(): void {
    this.searchQuery.set('');
    this.selectedScope.set('');
    this.selectedElectionId.set('');
    this.selectedPosition.set('');
    this.selectedPartyId.set('');
    this.selectedBeliefs.set([]);
    this.fetchCandidates();
  }

  getCandidateTags(candidate: CandidateDto): string[] {
    const combined = [...(candidate.beliefs ?? []), ...(candidate.keyWords ?? [])];
    return Array.from(new Set(combined));
  }

  openCandidate(candidateId: string): void {
    this.selectedCandidate.set(this.candidates().find((c) => c.id === candidateId) || null);
    this.router.navigate(['/candidates', candidateId]);
  }

  closeCandidate(): void {
    this.selectedCandidate.set(null);
  }
}
