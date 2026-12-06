import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';
import '../../../../test-setup';

import { CandidateListComponent } from './candidate-list';
import { CandidateService } from '../../../core/services/candidate/candidate.service';
import { CandidateDto } from '../../../shared/dtos/candidacy-dto';

describe('CandidateListComponent', () => {
  let component: CandidateListComponent;
  let fixture: ComponentFixture<CandidateListComponent>;
  let mockCandidateService: {
    getAllCandidates: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    mockCandidateService = {
      getAllCandidates: vi.fn().mockReturnValue(
        of<CandidateDto[]>([
          {
            id: 'cand-1',
            firstName: 'Ada',
            lastName: 'Lovelace',
            bio: 'Mathematician and reformer',
            agenda: 'Open education and science funding',
            keyWords: ['Science'],
            partyIds: [],
          },
          {
            id: 'cand-2',
            firstName: 'Alan',
            lastName: 'Turing',
            bio: 'Computing pioneer',
            agenda: 'Digital transparency and privacy',
            keyWords: [],
            partyIds: [],
          },
        ]),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [CandidateListComponent],
      providers: [
        provideTranslateService(),
        { provide: CandidateService, useValue: mockCandidateService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CandidateListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads candidates, preserves existing keywords, and applies fallback keywords when empty', () => {
    expect(component).toBeTruthy();
    expect(component.isLoading()).toBe(false);
    expect(component.candidates()).toHaveLength(2);
    expect(component.candidates()[0].keyWords).toEqual(['Science']);
    expect(component.candidates()[1].keyWords).toEqual(component.mockKeywords);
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

  it('clears selectedCandidate when closeCandidate is called', () => {
    component.selectedCandidate.set(component.candidates()[0]);
    expect(component.selectedCandidate()).not.toBeNull();

    component.closeCandidate();
    expect(component.selectedCandidate()).toBeNull();
  });
});
