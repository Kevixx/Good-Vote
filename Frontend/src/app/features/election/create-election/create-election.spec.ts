import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CreateElectionComponent } from './create-election';
import { ElectionService } from '../../../core/services/election/election.service';
import { ActivatedRoute, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';

describe('CreateElectionComponent', () => {
  let component: CreateElectionComponent;
  let fixture: ComponentFixture<CreateElectionComponent>;

  let mockElectionService: { createElection: ReturnType<typeof vi.fn> };
  let mockRouter: { navigate: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    mockElectionService = { createElection: vi.fn() };
    mockRouter = { navigate: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [CreateElectionComponent],
      providers: [
        { provide: ElectionService, useValue: mockElectionService },
        { provide: Router, useValue: mockRouter },
        { provide: ActivatedRoute, useValue: {} },
        provideTranslateService(),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CreateElectionComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create and set pageReady after view init', () => {
    expect(component).toBeTruthy();
    expect(component.pageReady()).toBe(true);
  });

  it('should navigate to dashboard on close', () => {
    component.onClose();
    expect(mockRouter.navigate).toHaveBeenCalledWith(['/dashboard']);
  });

  it('toggles suggested positions, adds custom positions without duplicates, and removes them', () => {
    component.togglePosition('Parliament');
    expect(component.selectedPositions()).toEqual(['Parliament']);

    component.customPosition = 'District Chair';
    component.addCustomPosition();
    expect(component.selectedPositions()).toEqual(['Parliament', 'District Chair']);
    expect(component.customPosition).toBe('');

    // Duplicate (case-insensitive) ignored
    component.customPosition = 'parliament';
    component.addCustomPosition();
    expect(component.selectedPositions()).toEqual(['Parliament', 'District Chair']);

    component.removePosition('District Chair');
    expect(component.selectedPositions()).toEqual(['Parliament']);

    component.togglePosition('Parliament');
    expect(component.selectedPositions()).toEqual([]);
  });

  it('should NOT submit if invalid or if End Date is before Start Date', () => {
    component.onSubmit();
    expect(mockElectionService.createElection).not.toHaveBeenCalled();

    component.electionForm.patchValue({
      title: 'Valid Title Here',
      description: 'This is a perfectly valid description over 20 characters.',
      startDate: '2026-10-15T12:00',
      endDate: '2026-10-10T12:00',
    });

    component.onSubmit();
    expect(component.electionForm.hasError('dateRangeInvalid')).toBe(true);
    expect(mockElectionService.createElection).not.toHaveBeenCalled();
  });

  it('should submit with scope, location, and positions then navigate to dashboard', () => {
    component.electionForm.patchValue({
      title: 'Copenhagen Municipal Election',
      description: 'This is a perfectly valid description over 20 characters.',
      scope: 'Municipal',
      country: 'Denmark',
      region: 'Capital Region',
      city: 'Copenhagen',
      startDate: '2026-10-10T12:00',
      endDate: '2026-10-15T12:00',
    });
    component.togglePosition('Mayor');
    mockElectionService.createElection.mockReturnValue(of({}));

    component.onSubmit();

    expect(component.isLoading()).toBe(false);
    expect(mockElectionService.createElection).toHaveBeenCalledWith({
      title: 'Copenhagen Municipal Election',
      description: 'This is a perfectly valid description over 20 characters.',
      scope: 'Municipal',
      country: 'Denmark',
      region: 'Capital Region',
      city: 'Copenhagen',
      positions: ['Mayor'],
      startDate: '2026-10-10T12:00',
      endDate: '2026-10-15T12:00',
    });
    expect(mockRouter.navigate).toHaveBeenCalledWith(['/dashboard']);
  });

  it('should handle errors, set errorMessage, and re-enable form on failure', () => {
    component.electionForm.patchValue({
      title: 'Valid Title Here',
      description: 'This is a perfectly valid description over 20 characters.',
      startDate: '2026-10-10T12:00',
      endDate: '2026-10-15T12:00',
    });
    mockElectionService.createElection.mockReturnValue(
      throwError(() => ({ error: { message: 'Elections cannot be scheduled in the past.' } })),
    );

    component.onSubmit();

    expect(component.errorMessage()).toBe('Elections cannot be scheduled in the past.');
    expect(component.isLoading()).toBe(false);
    expect(component.electionForm.enabled).toBe(true);
  });
});
