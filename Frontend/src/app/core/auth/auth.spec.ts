import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';

import { AuthService } from './auth.service';
import { environment } from '../../../environments/environment';

describe('AuthService', () => {
  let service: AuthService;

  const mockSupabaseClient = {
    auth: {
      signUp: vi.fn(),
      signInWithPassword: vi.fn(),
      getSession: vi.fn(),
      resetPasswordForEmail: vi.fn(),
      updateUser: vi.fn(),
      signOut: vi.fn(),
    },
  };

  beforeEach(() => {
    vi.clearAllMocks();

    TestBed.configureTestingModule({
      providers: [AuthService],
    });

    service = TestBed.inject(AuthService);
    (service as any).supabase = mockSupabaseClient;
  });

  it('registers a user and forwards custom metadata', async () => {
    mockSupabaseClient.auth.signUp.mockResolvedValue({
      data: { user: { id: 'user-1' } },
      error: null,
    });

    const result = await service.register({
      email: 'person@example.com',
      password: 'secret123',
      name: 'John Smith',
      phone: '1234567890',
    });

    expect(mockSupabaseClient.auth.signUp).toHaveBeenCalledWith({
      email: 'person@example.com',
      password: 'secret123',
      phone: '1234567890',
      options: {
        data: {
          name: 'John Smith',
        },
      },
    });
    expect(result).toEqual({ user: { id: 'user-1' } });
  });

  it('throws when Supabase returns an error during registration', async () => {
    const error = new Error('email taken');
    mockSupabaseClient.auth.signUp.mockResolvedValue({ data: null, error });

    await expect(
      service.register({ email: 'taken@example.com', password: 'secret', name: 'Jane' }),
    ).rejects.toThrow('email taken');
  });

  it('returns session data on successful login', async () => {
    const data = { user: { id: 'user-1' }, session: { access_token: 'abc' } };
    mockSupabaseClient.auth.signInWithPassword.mockResolvedValue({ data, error: null });

    await expect(
      service.login({ email: 'person@example.com', password: 'secret' }),
    ).resolves.toEqual(data);
  });

  it('throws when Supabase returns an error during login', async () => {
    const error = new Error('invalid login');
    mockSupabaseClient.auth.signInWithPassword.mockResolvedValue({ data: null, error });

    await expect(service.login({ email: 'person@example.com', password: 'wrong' })).rejects.toThrow(
      'invalid login',
    );
  });

  it('returns the current access token from the session', async () => {
    mockSupabaseClient.auth.getSession.mockResolvedValue({
      data: { session: { access_token: 'token-123' } },
    });

    await expect(service.getToken()).resolves.toBe('token-123');
  });

  it('returns null when there is no active session', async () => {
    mockSupabaseClient.auth.getSession.mockResolvedValue({
      data: { session: null },
    });

    await expect(service.getToken()).resolves.toBeNull();
  });

  it('builds the password reset redirect URL from the frontend environment', async () => {
    mockSupabaseClient.auth.resetPasswordForEmail.mockResolvedValue({ data: {}, error: null });

    await service.resetPassword('person@example.com');

    expect(mockSupabaseClient.auth.resetPasswordForEmail).toHaveBeenCalledWith(
      'person@example.com',
      {
        redirectTo: `${environment.url}/update-password`,
      },
    );
  });

  it('throws when password reset fails', async () => {
    mockSupabaseClient.auth.resetPasswordForEmail.mockResolvedValue({
      data: null,
      error: new Error('rate limit'),
    });

    await expect(service.resetPassword('person@example.com')).rejects.toThrow('rate limit');
  });

  it('updates the password through Supabase', async () => {
    mockSupabaseClient.auth.updateUser.mockResolvedValue({
      data: { user: { id: 'user-1' } },
      error: null,
    });

    await service.updatePassword('new-password');

    expect(mockSupabaseClient.auth.updateUser).toHaveBeenCalledWith({ password: 'new-password' });
  });

  it('throws when updating password fails', async () => {
    mockSupabaseClient.auth.updateUser.mockResolvedValue({
      data: null,
      error: new Error('weak password'),
    });

    await expect(service.updatePassword('123')).rejects.toThrow('weak password');
  });

  it('logs out through Supabase', async () => {
    mockSupabaseClient.auth.signOut.mockResolvedValue({ error: null });

    await expect(service.logout()).resolves.toBeUndefined();
    expect(mockSupabaseClient.auth.signOut).toHaveBeenCalledOnce();
  });

  it('throws when logout fails', async () => {
    mockSupabaseClient.auth.signOut.mockResolvedValue({ error: new Error('signout failed') });

    await expect(service.logout()).rejects.toThrow('signout failed');
  });
});
