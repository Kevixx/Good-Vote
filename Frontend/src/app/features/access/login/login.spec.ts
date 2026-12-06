import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { vi } from 'vitest';
import '../../../../test-setup';

import { AuthService } from '../../../core/auth/auth.service';
import { LoginComponent } from './login';

describe('LoginComponent', () => {
  let component: LoginComponent;
  let fixture: ComponentFixture<LoginComponent>;
  let authService: {
    login: ReturnType<typeof vi.fn>;
    register: ReturnType<typeof vi.fn>;
  };
  let router: Router;
  let translateService: TranslateService;

  beforeEach(async () => {
    authService = {
      login: vi.fn(),
      register: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AuthService, useValue: authService },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    translateService = TestBed.inject(TranslateService);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    vi.spyOn(translateService, 'instant').mockImplementation((key: string | string[]) =>
      Array.isArray(key) ? key.join(',') : key,
    );

    fixture = TestBed.createComponent(LoginComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create and mark pageReady after view init', () => {
    expect(component).toBeTruthy();
    expect(component.pageReady()).toBe(true);
  });

  it('toggles between login and registration modes and clears messages', () => {
    component.message.set('Old message');
    component.error.set('Old error');

    component.toggleMode();
    expect(component.isLoginMode).toBe(false);
    expect(component.message()).toBe('');
    expect(component.error()).toBe('');

    component.toggleMode();
    expect(component.isLoginMode).toBe(true);
  });

  it('logs in and navigates to /dashboard on success', async () => {
    authService.login.mockResolvedValue({ user: { id: 'u1' } });
    component.email = 'voter@example.com';
    component.password = 'secret123';

    await component.onSubmit();

    expect(authService.login).toHaveBeenCalledWith({
      email: 'voter@example.com',
      password: 'secret123',
    });
    expect(router.navigate).toHaveBeenCalledWith(['/dashboard']);
    expect(component.isLoading()).toBe(false);
  });

  it('blocks registration when passwords do not match', async () => {
    component.isLoginMode = false;
    component.email = 'new@example.com';
    component.name = 'New User';
    component.password = 'secret123';
    component.repeatPassword = 'different';

    await component.onSubmit();

    expect(authService.register).not.toHaveBeenCalled();
    expect(component.error()).toBe('ACCESS.COMMON.PASSWORD_MISMATCH');
    expect(component.isLoading()).toBe(false);
  });

  it('registers a new account, clears sensitive fields, and returns to login mode', async () => {
    authService.register.mockResolvedValue({ user: { id: 'u2' } });
    component.isLoginMode = false;
    component.email = 'new@example.com';
    component.name = 'New User';
    component.password = 'secret123';
    component.repeatPassword = 'secret123';

    await component.onSubmit();

    expect(authService.register).toHaveBeenCalledWith({
      email: 'new@example.com',
      password: 'secret123',
      name: 'New User',
    });
    expect(component.message()).toBe('ACCESS.LOGIN.MESSAGES.EMAIL_VERIFICATION');
    expect(component.password).toBe('');
    expect(component.repeatPassword).toBe('');
    expect(component.name).toBe('');
    expect(component.isLoginMode).toBe(true);
    expect(component.isLoading()).toBe(false);
  });

  it.each([
    ['Email not confirmed', 'ACCESS.LOGIN.MESSAGES.VERIFY_EMAIL'],
    ['Invalid login credentials', 'ACCESS.LOGIN.MESSAGES.INVALID_CREDENTIALS'],
    ['User already registered', 'ACCESS.LOGIN.MESSAGES.ACCOUNT_EXISTS'],
    ['Email rate limit exceeded', 'ACCESS.LOGIN.MESSAGES.RATE_LIMIT'],
    ['Too Many Requests', 'ACCESS.LOGIN.MESSAGES.RATE_LIMIT'],
    ['Custom backend error', 'Custom backend error'],
    ['', 'ACCESS.LOGIN.MESSAGES.UNEXPECTED_ERROR'],
  ])('maps auth error "%s" to "%s"', async (rawMessage, expectedError) => {
    authService.login.mockRejectedValue(new Error(rawMessage));

    await component.onSubmit();

    expect(component.error()).toBe(expectedError);
    expect(component.message()).toBe('');
    expect(component.isLoading()).toBe(false);
  });
});
