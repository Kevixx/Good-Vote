import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { vi } from 'vitest';

import { AuthService } from '../../../core/auth/auth.service';
import { ForgotPasswordComponent } from './forgot-password';

describe('ForgotPasswordComponent', () => {
  let component: ForgotPasswordComponent;
  let fixture: ComponentFixture<ForgotPasswordComponent>;
  let authService: {
    resetPassword: ReturnType<typeof vi.fn>;
  };
  let router: Router;
  let translateService: TranslateService;

  beforeEach(async () => {
    authService = {
      resetPassword: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [ForgotPasswordComponent],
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

    fixture = TestBed.createComponent(ForgotPasswordComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('creates the component and sets pageReady after view init', () => {
    expect(component).toBeTruthy();
    expect(component.pageReady()).toBe(true);
  });

  it('requests a password reset and shows a success message', async () => {
    authService.resetPassword.mockResolvedValue(undefined);
    component.email = 'person@example.com';

    await component.onSubmit();
    fixture.detectChanges();

    expect(authService.resetPassword).toHaveBeenCalledWith('person@example.com');
    expect(component.message()).toBe('ACCESS.FORGOT_PASSWORD.MESSAGES.SUCCESS');
    expect(component.error()).toBe('');
    expect(component.isLoading).toBe(false);
  });

  it('surfaces reset errors from the auth service', async () => {
    authService.resetPassword.mockRejectedValue(new Error('reset failed'));
    component.email = 'person@example.com';

    await component.onSubmit();
    fixture.detectChanges();

    expect(component.error()).toBe('reset failed');
    expect(component.message()).toBe('');
    expect(component.isLoading).toBe(false);
  });

  it('falls back to a generic error when no error details exist', async () => {
    authService.resetPassword.mockRejectedValue({});

    await component.onSubmit();

    expect(component.error()).toBe('ACCESS.FORGOT_PASSWORD.MESSAGES.GENERIC_ERROR');
  });

  it('navigates back to /login when onBack is called', () => {
    component.onBack();
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });
});
