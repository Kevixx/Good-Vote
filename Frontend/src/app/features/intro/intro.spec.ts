import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { By } from '@angular/platform-browser';
import { vi } from 'vitest';
import '../../../test-setup';

import { IntroComponent } from './intro';
import { AuthService } from '../../core/auth/auth.service';
import { ThemeService } from '../../core/services/theme.service';

describe('IntroComponent', () => {
  let component: IntroComponent;
  let fixture: ComponentFixture<IntroComponent>;
  let mockAuthService: { getToken: ReturnType<typeof vi.fn> };
  let router: Router;
  let themeService: ThemeService;

  const setupComponent = async (tokenResult: Promise<string | null>) => {
    mockAuthService = {
      getToken: vi.fn().mockReturnValue(tokenResult),
    };

    await TestBed.resetTestingModule();
    await TestBed.configureTestingModule({
      imports: [IntroComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AuthService, useValue: mockAuthService },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    themeService = TestBed.inject(ThemeService);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);

    fixture = TestBed.createComponent(IntroComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  it('renders the intro page for unauthenticated visitors and navigates to /login', async () => {
    await setupComponent(Promise.resolve(null));

    expect(component).toBeTruthy();
    expect(component.pageReady()).toBe(true);
    expect(component.isAuthenticated()).toBe(false);

    const problemCards = fixture.debugElement.queryAll(By.css('#problem .editorial-card'));
    const pillarCards = fixture.debugElement.queryAll(By.css('#solution .pillar-card'));
    const stepCards = fixture.debugElement.queryAll(By.css('.step-card'));

    expect(problemCards).toHaveLength(3);
    expect(pillarCards).toHaveLength(2);
    expect(stepCards).toHaveLength(3);

    component.navigatePrimary();
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });

  it('detects authenticated visitors and navigates to /dashboard on primary CTA', async () => {
    await setupComponent(Promise.resolve('valid-jwt-token'));

    expect(component.pageReady()).toBe(true);
    expect(component.isAuthenticated()).toBe(true);

    component.navigatePrimary();
    expect(router.navigate).toHaveBeenCalledWith(['/dashboard']);
  });

  it('falls back safely to unauthenticated state when getToken rejects', async () => {
    await setupComponent(Promise.reject(new Error('Auth unavailable')));

    expect(component.pageReady()).toBe(true);
    expect(component.isAuthenticated()).toBe(false);
  });

  it('smoothly scrolls to target sections and ignores unknown section ids', async () => {
    await setupComponent(Promise.resolve(null));

    const problemSection = fixture.nativeElement.querySelector('#problem') as HTMLElement;
    const scrollSpy = vi.fn();
    problemSection.scrollIntoView = scrollSpy;

    component.scrollToSection('problem');
    expect(scrollSpy).toHaveBeenCalledWith({ behavior: 'smooth', block: 'start' });

    expect(() => component.scrollToSection('non-existent')).not.toThrow();
  });

  it('toggles theme when clicking the header theme button', async () => {
    await setupComponent(Promise.resolve(null));

    const toggleSpy = vi.spyOn(themeService, 'toggleTheme');
    const toggleBtn = fixture.debugElement.query(By.css('.toggle-theme'));
    toggleBtn.triggerEventHandler('click');

    expect(toggleSpy).toHaveBeenCalledOnce();
  });
});
