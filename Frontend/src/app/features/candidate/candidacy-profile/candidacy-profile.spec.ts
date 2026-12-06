import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CandidacyProfileComponent } from './candidacy-profile';
import { CandidateService } from '../../../core/services/candidate/candidate.service';
import { PartyService } from '../../../core/services/party/party.service';
import { ElectionService } from '../../../core/services/election/election.service';
import { ActivatedRoute, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { CandidateDto } from '../../../shared/dtos/candidacy-dto';
import { ElectionDto } from '../../../shared/dtos/election-dto';
import { PartyDto } from '../../../shared/dtos/party-dto';

describe('CandidacyProfileComponent', () => {
  let component: CandidacyProfileComponent;
  let fixture: ComponentFixture<CandidacyProfileComponent>;

  let mockCandidateService: {
    createCandidateProfile: ReturnType<typeof vi.fn>;
    updateCandidateProfile: ReturnType<typeof vi.fn>;
    deleteCandidateProfile: ReturnType<typeof vi.fn>;
    getMyCandidateProfile: ReturnType<typeof vi.fn>;
    getBeliefPool: ReturnType<typeof vi.fn>;
  };
  let mockPartyService: { getAllParties: ReturnType<typeof vi.fn> };
  let mockElectionService: { getAllElections: ReturnType<typeof vi.fn> };
  let mockRouter: { navigate: ReturnType<typeof vi.fn> };

  const sampleParties: PartyDto[] = [
    { id: 'party-1', name: 'Open Future', description: 'Transparent governance' },
  ];
  const sampleElections: ElectionDto[] = [
    {
      id: 'el-1',
      title: 'National Parliament 2027',
      description: 'General election',
      scope: 'National',
      positions: ['Parliament', 'Prime Minister'],
      startDate: '2027-05-01T08:00Z',
      endDate: '2027-05-01T20:00Z',
    },
  ];
  const existingProfile: CandidateDto = {
    id: 'cand-1',
    firstName: 'Kevin',
    lastName: 'Kluka',
    bio: 'Experienced civic advocate focused on open government.',
    linkedInUrl: 'https://linkedin.com/in/kevin',
    agenda: 'Transparent budgets and digital public services.',
    keyWords: ['Transparency', 'Digital'],
    beliefs: ['Education'],
    partyIds: ['party-1'],
    elections: [
      {
        electionId: 'el-1',
        electionTitle: 'National Parliament 2027',
        electionScope: 'National',
        position: 'Parliament',
      },
    ],
  };

  beforeEach(async () => {
    mockCandidateService = {
      createCandidateProfile: vi.fn(),
      updateCandidateProfile: vi.fn(),
      deleteCandidateProfile: vi.fn(),
      getMyCandidateProfile: vi.fn().mockReturnValue(of(null)),
      getBeliefPool: vi.fn().mockReturnValue(of(['Climate Action', 'Education', 'Open Science'])),
    };
    mockPartyService = { getAllParties: vi.fn().mockReturnValue(of(sampleParties)) };
    mockElectionService = { getAllElections: vi.fn().mockReturnValue(of(sampleElections)) };
    mockRouter = { navigate: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [CandidacyProfileComponent],
      providers: [
        { provide: CandidateService, useValue: mockCandidateService },
        { provide: PartyService, useValue: mockPartyService },
        { provide: ElectionService, useValue: mockElectionService },
        { provide: Router, useValue: mockRouter },
        { provide: ActivatedRoute, useValue: {} },
        provideTranslateService(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CandidacyProfileComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('initializes empty state with available parties and elections on 204 No Content', () => {
    expect(component).toBeTruthy();
    expect(component.pageReady()).toBe(true);
    expect(component.candidacyExists()).toBe(false);
    expect(component.availableParties()).toEqual(sampleParties);
    expect(component.availableElections()).toEqual(sampleElections);
  });

  it('loads existing profile, detects changes across beliefs/parties/elections', () => {
    mockCandidateService.getMyCandidateProfile.mockReturnValue(of(existingProfile));

    component.ngOnInit();
    fixture.detectChanges();

    expect(component.candidacyExists()).toBe(true);
    expect(component.noChangesMade()).toBe(true);

    component.toggleBelief('Climate Action');
    expect(component.profileForm.controls.beliefs.value).toEqual(['Education', 'Climate Action']);
    expect(component.noChangesMade()).toBe(false);

    component.toggleParty('party-1');
    expect(component.profileForm.controls.partyIds.value).toEqual([]);
  });

  it('adds a custom belief to the shared pool and selects it without duplicating', () => {
    expect(component.availableBeliefs()).toContain('Open Science');

    component.customBelief = 'Rural Transit';
    component.addCustomBelief();
    expect(component.availableBeliefs()).toContain('Rural Transit');
    expect(component.profileForm.controls.beliefs.value).toContain('Rural Transit');
    expect(component.customBelief).toBe('');

    // Re-adding with different case does not duplicate
    component.customBelief = 'rural transit';
    component.addCustomBelief();
    expect(
      component.profileForm.controls.beliefs.value.filter(
        (b) => b.toLowerCase() === 'rural transit',
      ),
    ).toHaveLength(1);
  });

  it('adds and removes election/position registrations without duplicates', () => {
    component.onElectionSelected('el-1');
    expect(component.selectedPosition()).toBe('Parliament');

    component.addElectionRegistration();
    component.addElectionRegistration(); // duplicate ignored
    expect(component.selectedElections()).toHaveLength(1);
    expect(component.selectedElections()[0].position).toBe('Parliament');

    component.removeElectionRegistration('el-1', 'Parliament');
    expect(component.selectedElections()).toHaveLength(0);
  });

  it('sets a generic error message when loading profile fails', () => {
    mockCandidateService.getMyCandidateProfile.mockReturnValue(
      throwError(() => ({ status: 500 })),
    );

    component.ngOnInit();

    expect(component.errorMessage()).toBe('CANDIDATE.CANDIDACY.MESSAGES.GENERIC_ERROR');
    expect(component.pageReady()).toBe(true);
  });

  it('validates fields and blocks invalid submissions', () => {
    expect(component.isFieldInvalid('firstName', 'required')).toBe(false);
    component.profileForm.controls.firstName.markAsTouched();
    expect(component.isFieldInvalid('firstName', 'required')).toBe(true);

    component.profileForm.patchValue({
      firstName: 'Kevin',
      lastName: 'LastName',
      agenda: 'This is a valid agenda over 20 chars',
      bio: 'Too short',
    });

    component.onSubmit();
    expect(mockCandidateService.createCandidateProfile).not.toHaveBeenCalled();
  });

  it('creates a new profile with beliefs and election enrollments then navigates to /dashboard', () => {
    component.profileForm.patchValue({
      firstName: 'Kevin',
      lastName: 'LastName',
      bio: 'This is a perfectly valid bio that is over 20 characters long.',
      linkedInUrl: '',
      agenda: 'This is a perfectly valid agenda over 20 chars',
      keyWords: [],
      beliefs: ['Healthcare'],
      partyIds: ['party-1'],
    });
    component.onElectionSelected('el-1');
    component.addElectionRegistration();
    mockCandidateService.createCandidateProfile.mockReturnValue(of({}));

    component.onSubmit();

    expect(component.isLoading()).toBe(false);
    expect(mockCandidateService.createCandidateProfile).toHaveBeenCalledWith(
      expect.objectContaining({
        firstName: 'Kevin',
        beliefs: ['Healthcare'],
        partyIds: ['party-1'],
        elections: [{ electionId: 'el-1', position: 'Parliament' }],
      }),
    );
    expect(mockRouter.navigate).toHaveBeenCalledWith(['/dashboard']);
  });

  it('updates an existing profile when candidacyExists is true', () => {
    mockCandidateService.getMyCandidateProfile.mockReturnValue(of(existingProfile));
    mockCandidateService.updateCandidateProfile.mockReturnValue(of(existingProfile));

    component.ngOnInit();
    component.profileForm.controls.bio.setValue(
      'Updated bio that is well over twenty characters long.',
    );
    component.onSubmit();

    expect(mockCandidateService.updateCandidateProfile).toHaveBeenCalledWith(
      expect.objectContaining({
        id: 'cand-1',
        bio: 'Updated bio that is well over twenty characters long.',
      }),
    );
    expect(mockRouter.navigate).toHaveBeenCalledWith(['/dashboard']);
  });

  it('handles submit errors, delete confirmation/errors, and onClose', () => {
    component.profileForm.patchValue({
      firstName: 'Kevin',
      lastName: 'LastName',
      bio: 'This is a perfectly valid bio that is over 20 characters long.',
      agenda: 'This is a perfectly valid agenda over 20 chars',
    });
    mockCandidateService.createCandidateProfile.mockReturnValue(
      throwError(() => ({ error: { message: 'Profile already exists' } })),
    );

    component.onSubmit();
    expect(component.errorMessage()).toBe('Profile already exists');
    expect(component.profileForm.enabled).toBe(true);

    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false);
    component.onDelete();
    expect(mockCandidateService.deleteCandidateProfile).not.toHaveBeenCalled();

    confirmSpy.mockReturnValue(true);
    mockCandidateService.deleteCandidateProfile.mockReturnValue(of({}));
    component.onDelete();
    expect(mockCandidateService.deleteCandidateProfile).toHaveBeenCalledOnce();
    expect(mockRouter.navigate).toHaveBeenCalledWith(['/dashboard']);

    mockCandidateService.deleteCandidateProfile.mockReturnValue(
      throwError(() => ({ error: { message: 'Delete failed' } })),
    );
    component.onDelete();
    expect(component.errorMessage()).toBe('Delete failed');
    confirmSpy.mockRestore();

    component.onClose();
    expect(mockRouter.navigate).toHaveBeenCalledWith(['/dashboard']);
  });
});
