import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter, Router } from '@angular/router';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { AuthService } from '../../../core/auth/auth.service';
import { UpdatePasswordComponent } from './update-password';

describe('UpdatePasswordComponent', () => {
  let component: UpdatePasswordComponent;
  let fixture: ComponentFixture<UpdatePasswordComponent>;
  let authService: {
    updatePassword: ReturnType<typeof vi.fn>;
    logout: ReturnType<typeof vi.fn>;
  };
  let router: Router;
  let translateService: TranslateService;

  const configureWithFragment = async (fragmentValue: string) => {
    await TestBed.resetTestingModule();
    await TestBed.configureTestingModule({
      imports: [UpdatePasswordComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AuthService, useValue: authService },
        { provide: ActivatedRoute, useValue: { fragment: of(fragmentValue) } },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    translateService = TestBed.inject(TranslateService);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    vi.spyOn(translateService, 'instant').mockImplementation((key: string | string[]) =>
      Array.isArray(key) ? key.join(',') : key,
    );

    fixture = TestBed.createComponent(UpdatePasswordComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  };

  beforeEach(async () => {
    authService = {
      updatePassword: vi.fn(),
      logout: vi.fn().mockResolvedValue(undefined),
    };
    await configureWithFragment('');
  });

  it('creates the component and marks pageReady', () => {
    expect(component).toBeTruthy();
    expect(component.pageReady()).toBe(true);
  });

  it('shows decoded error_description when the fragment contains an error', async () => {
    await configureWithFragment('error=access_denied&error_description=Link+expired');

    expect(component.hasError).toBe(true);
    expect(component.error()).toBe('Link expired');
  });

  it('shows fallback invalid-link message when fragment error has no description', async () => {
    await configureWithFragment('error=access_denied');

    expect(component.hasError).toBe(true);
    expect(component.error()).toBe('ACCESS.UPDATE_PASSWORD.MESSAGES.INVALID_LINK');
  });

  it('blocks submission when passwords do not match', async () => {
    component.newPassword = 'new-password';
    component.repeatPassword = 'other-password';

    await component.onSubmit();

    expect(authService.updatePassword).not.toHaveBeenCalled();
    expect(component.error()).toBe('ACCESS.COMMON.PASSWORD_MISMATCH');
    expect(component.isLoading).toBe(false);
  });

  it('updates the password, logs out, and redirects back to login', async () => {
    authService.updatePassword.mockResolvedValue(undefined);

    const setTimeoutSpy = vi.spyOn(window, 'setTimeout').mockImplementation(((
      handler: TimerHandler,
    ) => {
      if (typeof handler === 'function') {
        handler();
      }
      return 0 as any;
    }) as typeof setTimeout);

    component.newPassword = 'new-password';
    component.repeatPassword = 'new-password';

    await component.onSubmit();
    await Promise.resolve();

    expect(authService.updatePassword).toHaveBeenCalledWith('new-password');
    expect(component.message()).toBe('ACCESS.UPDATE_PASSWORD.MESSAGES.SUCCESS');
    expect(authService.logout).toHaveBeenCalledOnce();
    expect(router.navigate).toHaveBeenCalledWith(['/login']);

    setTimeoutSpy.mockRestore();
  });

  it('surfaces password update errors and falls back to generic message', async () => {
    authService.updatePassword.mockRejectedValue(new Error('update failed'));
    component.newPassword = 'new-password';
    component.repeatPassword = 'new-password';

    await component.onSubmit();
    expect(component.error()).toBe('update failed');
    expect(component.message()).toBe('');

    authService.updatePassword.mockRejectedValue({});
    await component.onSubmit();
    expect(component.error()).toBe('ACCESS.UPDATE_PASSWORD.MESSAGES.GENERIC_ERROR');
  });
});
