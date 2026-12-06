import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  CanActivateFn,
  provideRouter,
  Router,
  RouterStateSnapshot,
  UrlTree,
} from '@angular/router';
import { firstValueFrom, Observable, of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { candidateGuard } from './candidate-guard';
import { CandidateService } from '../services/candidate/candidate.service';

describe('candidateGuard', () => {
  let mockCandidateService: { checkCandidacy: ReturnType<typeof vi.fn> };
  let router: Router;

  const executeGuard: CanActivateFn = (...guardParameters) =>
    TestBed.runInInjectionContext(() => candidateGuard(...guardParameters));

  beforeEach(() => {
    mockCandidateService = {
      checkCandidacy: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: CandidateService, useValue: mockCandidateService },
      ],
    });

    router = TestBed.inject(Router);
  });

  it('allows access when the user is a registered candidate', async () => {
    mockCandidateService.checkCandidacy.mockReturnValue(of(true));

    const result$ = executeGuard(
      {} as ActivatedRouteSnapshot,
      {} as RouterStateSnapshot,
    ) as Observable<boolean | UrlTree>;

    await expect(firstValueFrom(result$)).resolves.toBe(true);
  });

  it('redirects non-candidates to /create-profile', async () => {
    mockCandidateService.checkCandidacy.mockReturnValue(of(false));

    const result$ = executeGuard(
      {} as ActivatedRouteSnapshot,
      {} as RouterStateSnapshot,
    ) as Observable<boolean | UrlTree>;

    const result = await firstValueFrom(result$);
    expect(result).toBeInstanceOf(UrlTree);
    expect(router.serializeUrl(result as UrlTree)).toBe('/create-profile');
  });

  it('redirects to /dashboard when the candidacy check fails', async () => {
    mockCandidateService.checkCandidacy.mockReturnValue(
      throwError(() => new Error('Network error')),
    );

    const result$ = executeGuard(
      {} as ActivatedRouteSnapshot,
      {} as RouterStateSnapshot,
    ) as Observable<boolean | UrlTree>;

    const result = await firstValueFrom(result$);
    expect(result).toBeInstanceOf(UrlTree);
    expect(router.serializeUrl(result as UrlTree)).toBe('/dashboard');
  });
});
