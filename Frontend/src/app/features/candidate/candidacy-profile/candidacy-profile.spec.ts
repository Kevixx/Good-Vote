import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CandidacyProfileComponent } from './candidacy-profile';
import { CandidateService } from '../../../core/services/candidate/candidate.service';
import { ActivatedRoute, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { CandidateDto } from '../../../shared/dtos/candidacy-dto';

describe('CandidacyProfileComponent', () => {
  let component: CandidacyProfileComponent;
  let fixture: ComponentFixture<CandidacyProfileComponent>;

  let mockCandidateService: {
    createCandidateProfile: ReturnType<typeof vi.fn>;
    updateCandidateProfile: ReturnType<typeof vi.fn>;
    deleteCandidateProfile: ReturnType<typeof vi.fn>;
    getMyCandidateProfile: ReturnType<typeof vi.fn>;
  };
  let mockRouter: {
    navigate: ReturnType<typeof vi.fn>;
  };

  const existingProfile: CandidateDto = {
    id: 'cand-1',
    firstName: 'Kevin',
    lastName: 'Kluka',
    bio: 'Experienced civic advocate focused on open government.',
    linkedInUrl: 'https://linkedin.com/in/kevin',
    agenda: 'Transparent budgets and digital public services.',
    keyWords: ['Transparency', 'Digital'],
    partyIds: ['party-1'],
  };

  beforeEach(async () => {
    mockCandidateService = {
      createCandidateProfile: vi.fn(),
      updateCandidateProfile: vi.fn(),
      deleteCandidateProfile: vi.fn(),
      getMyCandidateProfile: vi.fn().mockReturnValue(of(null)),
    };
    mockRouter = {
      navigate: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [CandidacyProfileComponent],
      providers: [
        { provide: CandidateService, useValue: mockCandidateService },
        { provide: Router, useValue: mockRouter },
        { provide: ActivatedRoute, useValue: {} },
        provideTranslateService(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CandidacyProfileComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create and initialize empty state when no profile exists (204 No Content)', () => {
    expect(component).toBeTruthy();
    expect(component.pageReady()).toBe(true);
    expect(component.candidacyExists()).toBe(false);
  });

  it('loads and patches form when an existing candidate profile is returned', () => {
    mockCandidateService.getMyCandidateProfile.mockReturnValue(of(existingProfile));

    component.ngOnInit();
    fixture.detectChanges();

    expect(component.candidacyExists()).toBe(true);
    expect(component.pageReady()).toBe(true);
    expect(component.profileForm.controls.firstName.value).toBe('Kevin');
    expect(component.noChangesMade()).toBe(true);

    component.profileForm.controls.firstName.setValue('Changed');
    expect(component.noChangesMade()).toBe(false);
  });

  it('sets a generic error message when loading profile fails', () => {
    mockCandidateService.getMyCandidateProfile.mockReturnValue(
      throwError(() => ({ status: 500 })),
    );

    component.ngOnInit();

    expect(component.errorMessage()).toBe('CANDIDATE.CANDIDACY.MESSAGES.GENERIC_ERROR');
    expect(component.pageReady()).toBe(true);
  });

  it('reports field invalidity only when touched or dirty', () => {
    expect(component.isFieldInvalid('firstName', 'required')).toBe(false);

    component.profileForm.controls.firstName.markAsTouched();
    expect(component.isFieldInvalid('firstName', 'required')).toBe(true);
  });

  it('should NOT submit if the form is invalid (bio too short)', () => {
    component.profileForm.patchValue({
      firstName: 'Kevin',
      lastName: 'LastName',
      agenda: 'This is a valid agenda over 20 chars',
      bio: 'Too short',
    });

    component.onSubmit();

    expect(component.profileForm.invalid).toBe(true);
    expect(mockCandidateService.createCandidateProfile).not.toHaveBeenCalled();
  });

  it('creates a new profile, navigates to dashboard, and stops loading on success', () => {
    const validData = {
      firstName: 'Kevin',
      lastName: 'LastName',
      bio: 'This is a perfectly valid bio that is over 20 characters long.',
      linkedInUrl: '',
      agenda: 'This is a perfectly valid agenda over 20 chars',
      keyWords: [],
      partyIds: [],
    };

    component.profileForm.setValue(validData);
    mockCandidateService.createCandidateProfile.mockReturnValue(of({}));

    component.onSubmit();

    expect(component.isLoading()).toBe(false);
    expect(mockCandidateService.createCandidateProfile).toHaveBeenCalledWith(validData);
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

  it('handles submit errors, sets errorMessage, and re-enables form on failure', () => {
    component.profileForm.patchValue({
      firstName: 'Kevin',
      lastName: 'LastName',
      bio: 'This is a perfectly valid bio that is over 20 characters long.',
      agenda: 'This is a perfectly valid agenda over 20 chars',
    });

    const mockError = { error: { message: 'Profile already exists' } };
    mockCandidateService.createCandidateProfile.mockReturnValue(throwError(() => mockError));

    component.onSubmit();

    expect(component.errorMessage()).toBe('Profile already exists');
    expect(component.isLoading()).toBe(false);
    expect(component.profileForm.enabled).toBe(true);
    expect(mockRouter.navigate).not.toHaveBeenCalled();
  });

  it('does not delete profile if user cancels confirmation dialog', () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false);

    component.onDelete();

    expect(mockCandidateService.deleteCandidateProfile).not.toHaveBeenCalled();
    confirmSpy.mockRestore();
  });

  it('deletes profile and navigates to /dashboard when confirmed', () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true);
    mockCandidateService.deleteCandidateProfile.mockReturnValue(of({}));

    component.onDelete();

    expect(mockCandidateService.deleteCandidateProfile).toHaveBeenCalledOnce();
    expect(component.isLoading()).toBe(false);
    expect(mockRouter.navigate).toHaveBeenCalledWith(['/dashboard']);
    confirmSpy.mockRestore();
  });

  it('handles delete error and re-enables form', () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true);
    mockCandidateService.deleteCandidateProfile.mockReturnValue(
      throwError(() => ({ error: { message: 'Delete failed' } })),
    );

    component.onDelete();

    expect(component.errorMessage()).toBe('Delete failed');
    expect(component.isLoading()).toBe(false);
    expect(component.profileForm.enabled).toBe(true);
    confirmSpy.mockRestore();
  });

  it('navigates to /dashboard when onClose is called', () => {
    component.onClose();
    expect(mockRouter.navigate).toHaveBeenCalledWith(['/dashboard']);
  });
});
