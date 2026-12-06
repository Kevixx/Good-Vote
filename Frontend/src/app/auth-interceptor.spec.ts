import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { vi } from 'vitest';

import { authInterceptor } from './auth-interceptor';
import { AuthService } from './core/auth/auth.service';

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let mockAuthService: { getToken: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    mockAuthService = {
      getToken: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: mockAuthService },
      ],
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('attaches the Bearer token header when a session token exists', async () => {
    mockAuthService.getToken.mockResolvedValue('jwt-abc-123');

    const responsePromise = new Promise<unknown>((resolve) => {
      http.get('/api/candidate').subscribe((res) => resolve(res));
    });

    await Promise.resolve();

    const req = httpMock.expectOne('/api/candidate');
    expect(req.request.headers.get('Authorization')).toBe('Bearer jwt-abc-123');
    req.flush({ ok: true });

    await expect(responsePromise).resolves.toEqual({ ok: true });
  });

  it('forwards the request without an Authorization header when no token exists', async () => {
    mockAuthService.getToken.mockResolvedValue(null);

    const responsePromise = new Promise<unknown>((resolve) => {
      http.get('/api/candidate/all').subscribe((res) => resolve(res));
    });

    await Promise.resolve();

    const req = httpMock.expectOne('/api/candidate/all');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush([]);

    await expect(responsePromise).resolves.toEqual([]);
  });
});
