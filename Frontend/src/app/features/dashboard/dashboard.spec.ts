import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { DashboardComponent } from './dashboard';
import { AuthService } from '../../core/auth/auth.service';
import { CandidateService } from '../../core/services/candidate/candidate.service';
import { ElectionService } from '../../core/services/election/election.service';
import { PartyService } from '../../core/services/party/party.service';

describe('DashboardComponent', () => {
  let component: DashboardComponent;
  let fixture: ComponentFixture<DashboardComponent>;
  let mockAuthService: { logout: ReturnType<typeof vi.fn> };
  let mockCandidateService: {
    checkCandidacy: ReturnType<typeof vi.fn>;
    getAllCandidates: ReturnType<typeof vi.fn>;
    getBeliefPool: ReturnType<typeof vi.fn>;
  };
  let mockElectionService: { getAllElections: ReturnType<typeof vi.fn> };
  let mockPartyService: { getAllParties: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(async () => {
    mockAuthService = { logout: vi.fn().mockResolvedValue(undefined) };
    mockCandidateService = {
      checkCandidacy: vi.fn().mockReturnValue(of(true)),
      getAllCandidates: vi.fn().mockReturnValue(of([])),
      getBeliefPool: vi.fn().mockReturnValue(of([])),
    };
    mockElectionService = { getAllElections: vi.fn().mockReturnValue(of([])) };
    mockPartyService = { getAllParties: vi.fn().mockReturnValue(of([])) };

    await TestBed.configureTestingModule({
      imports: [DashboardComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AuthService, useValue: mockAuthService },
        { provide: CandidateService, useValue: mockCandidateService },
        { provide: ElectionService, useValue: mockElectionService },
        { provide: PartyService, useValue: mockPartyService },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);

    fixture = TestBed.createComponent(DashboardComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('creates the component and checks candidacy status on init', () => {
    expect(component).toBeTruthy();
    expect(mockCandidateService.checkCandidacy).toHaveBeenCalledOnce();
    expect(component.isCandidate()).toBe(true);
    expect(component.isLoading()).toBe(false);
  });

  it('handles errors when checking candidacy status', () => {
    const consoleSpy = vi.spyOn(console, 'error').mockImplementation(() => {});
    mockCandidateService.checkCandidacy.mockReturnValue(
      throwError(() => new Error('Backend error')),
    );

    component.checkCandidateStatus();

    expect(component.isLoading()).toBe(false);
    expect(consoleSpy).toHaveBeenCalled();
    consoleSpy.mockRestore();
  });

  it('logs out and redirects to /login on success', async () => {
    await component.onLogout();

    expect(mockAuthService.logout).toHaveBeenCalledOnce();
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });

  it('logs error without navigating when logout fails', async () => {
    const consoleSpy = vi.spyOn(console, 'error').mockImplementation(() => {});
    mockAuthService.logout.mockRejectedValue(new Error('Logout failed'));

    await component.onLogout();

    expect(router.navigate).not.toHaveBeenCalled();
    expect(consoleSpy).toHaveBeenCalled();
    consoleSpy.mockRestore();
  });
});
