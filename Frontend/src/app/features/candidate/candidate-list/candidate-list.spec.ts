import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';
import '../../../../test-setup';

import { CandidateListComponent } from './candidate-list';
import { CandidateService } from '../../../core/services/candidate/candidate.service';
import { ElectionService } from '../../../core/services/election/election.service';
import { PartyService } from '../../../core/services/party/party.service';
import { CandidateDto } from '../../../shared/dtos/candidacy-dto';
import { ElectionDto } from '../../../shared/dtos/election-dto';
import { PartyDto } from '../../../shared/dtos/party-dto';

describe('CandidateListComponent', () => {
  let component: CandidateListComponent;
  let fixture: ComponentFixture<CandidateListComponent>;
  let mockCandidateService: {
    getAllCandidates: ReturnType<typeof vi.fn>;
    getBeliefPool: ReturnType<typeof vi.fn>;
  };
  let mockElectionService: { getAllElections: ReturnType<typeof vi.fn> };
  let mockPartyService: { getAllParties: ReturnType<typeof vi.fn> };
  let router: Router;

  const sampleCandidates: CandidateDto[] = [
    {
      id: 'cand-1',
      firstName: 'Ada',
      lastName: 'Lovelace',
      bio: 'Mathematician and reformer',
      agenda: 'Open education and science funding',
      beliefs: ['Education'],
      keyWords: ['Science'],
      partyIds: ['p-1'],
    },
    {
      id: 'cand-2',
      firstName: 'Alan',
      lastName: 'Turing',
      bio: 'Computing pioneer',
      agenda: 'Digital transparency and privacy',
      beliefs: ['Digital Privacy'],
      keyWords: [],
      partyIds: [],
    },
  ];
  const sampleElections: ElectionDto[] = [
    {
      id: 'el-1',
      title: 'EU Parliament 2029',
      description: 'EU vote',
      scope: 'Supranational',
      positions: ['EU Parliament'],
      startDate: '2029-06-01T08:00Z',
      endDate: '2029-06-04T20:00Z',
    },
    {
      id: 'el-2',
      title: 'Copenhagen Mayor',
      description: 'City vote',
      scope: 'Municipal',
      positions: ['Mayor', 'District Chair'],
      startDate: '2027-11-01T08:00Z',
      endDate: '2027-11-01T20:00Z',
    },
  ];
  const sampleParties: PartyDto[] = [
    { id: 'p-1', name: 'Forward Coalition', description: 'Open policies' },
  ];

  beforeEach(async () => {
    mockCandidateService = {
      getAllCandidates: vi.fn().mockReturnValue(of(sampleCandidates)),
      getBeliefPool: vi.fn().mockReturnValue(of(['Education', 'Digital Privacy', 'Rural Transit'])),
    };
    mockElectionService = {
      getAllElections: vi.fn().mockReturnValue(of(sampleElections)),
    };
    mockPartyService = {
      getAllParties: vi.fn().mockReturnValue(of(sampleParties)),
    };

    await TestBed.configureTestingModule({
      imports: [CandidateListComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: CandidateService, useValue: mockCandidateService },
        { provide: ElectionService, useValue: mockElectionService },
        { provide: PartyService, useValue: mockPartyService },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);

    fixture = TestBed.createComponent(CandidateListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads candidates, elections, parties, and merges beliefs with keywords', () => {
    expect(component).toBeTruthy();
    expect(component.isLoading()).toBe(false);
    expect(component.candidates()).toHaveLength(2);
    expect(component.elections()).toHaveLength(2);
    expect(component.parties()).toHaveLength(1);
    expect(component.availablePositions()).toContain('District Chair');
    expect(component.beliefOptions()).toContain('Rural Transit');
    expect(component.getCandidateTags(sampleCandidates[0])).toEqual(['Education', 'Science']);
  });

  it('filters candidates by beliefs, scope, election, position, party, and search query', () => {
    component.searchQuery.set('Ada');
    component.onSearchSubmit();
    expect(mockCandidateService.getAllCandidates).toHaveBeenLastCalledWith(
      expect.objectContaining({ q: 'Ada' }),
    );

    component.toggleBelief('Education');
    expect(mockCandidateService.getAllCandidates).toHaveBeenLastCalledWith(
      expect.objectContaining({ beliefs: ['Education'] }),
    );

    component.onElectionChange('el-1');
    component.onScopeChange('Municipal'); // Clears incompatible el-1!
    expect(component.selectedElectionId()).toBe('');
    expect(component.filteredElections()).toHaveLength(1);

    component.onPositionChange('Mayor');
    component.onPartyChange('p-1');
    expect(mockCandidateService.getAllCandidates).toHaveBeenLastCalledWith(
      expect.objectContaining({
        scope: 'Municipal',
        position: 'Mayor',
        partyId: 'p-1',
        beliefs: ['Education'],
      }),
    );

    component.clearFilters();
    expect(component.hasActiveFilters()).toBe(false);
    expect(mockCandidateService.getAllCandidates).toHaveBeenLastCalledWith(undefined);
  });

  it('navigates to /candidates/:id when opening a candidate and clears on closeCandidate', () => {
    component.openCandidate('cand-1');
    expect(component.selectedCandidate()?.id).toBe('cand-1');
    expect(router.navigate).toHaveBeenCalledWith(['/candidates', 'cand-1']);

    component.closeCandidate();
    expect(component.selectedCandidate()).toBeNull();
  });

  it('stops loading and logs error when fetching candidates fails', () => {
    const consoleSpy = vi.spyOn(console, 'error').mockImplementation(() => {});
    mockCandidateService.getAllCandidates.mockReturnValue(
      throwError(() => new Error('API unavailable')),
    );

    component.fetchCandidates();

    expect(component.isLoading()).toBe(false);
    expect(consoleSpy).toHaveBeenCalled();
    consoleSpy.mockRestore();
  });

  it('shuffles discovery candidates in an unbiased randomized order without losing entries', () => {
    const ordered: CandidateDto[] = Array.from({ length: 12 }, (_, idx) => ({
      id: `cand-${idx}`,
      firstName: `Candidate${String.fromCharCode(65 + idx)}`,
      lastName: 'Equal',
      agenda: 'Equal civic visibility',
      partyIds: [],
    }));

    const seenOrders = new Set<string>();
    for (let run = 0; run < 5; run++) {
      const shuffled = component.shuffleUnbiased(ordered);
      expect(shuffled).toHaveLength(ordered.length);
      expect(shuffled.map((c) => c.id).sort()).toEqual(ordered.map((c) => c.id).sort());
      seenOrders.add(shuffled.map((c) => c.id).join(','));
    }

    expect(seenOrders.size).toBeGreaterThan(1);
  });
});
