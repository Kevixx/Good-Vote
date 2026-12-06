import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { By } from '@angular/platform-browser';
import { Pipe, PipeTransform } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';
import '../../../../test-setup';

import { NavbarComponent } from './navbar';
import { AuthService } from '../../../core/auth/auth.service';
import { CandidateService } from '../../../core/services/candidate/candidate.service';

@Pipe({ name: 'translate', standalone: true })
class MockTranslatePipe implements PipeTransform {
  transform(value: string): string {
    return value;
  }
}

describe('NavbarComponent', () => {
  let component: NavbarComponent;
  let fixture: ComponentFixture<NavbarComponent>;
  let mockAuthService: { logout: ReturnType<typeof vi.fn> };
  let mockCandidateService: { checkCandidacy: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(async () => {
    mockAuthService = {
      logout: vi.fn().mockResolvedValue(undefined),
    };
    mockCandidateService = {
      checkCandidacy: vi.fn().mockReturnValue(of(true)),
    };

    await TestBed.configureTestingModule({
      imports: [NavbarComponent],
      providers: [
        provideRouter([{ path: '**', component: NavbarComponent }]),
        { provide: AuthService, useValue: mockAuthService },
        { provide: CandidateService, useValue: mockCandidateService },
      ],
    })
      .overrideComponent(NavbarComponent, {
        remove: { imports: [TranslatePipe] },
        add: { imports: [MockTranslatePipe] },
      })
      .compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);

    fixture = TestBed.createComponent(NavbarComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('creates the component and resolves candidacy status', () => {
    expect(component).toBeTruthy();
    expect(component.pageReady()).toBe(true);
    expect(component.isCandidate()).toBe(true);
  });

  it('sets isCandidate to false when checkCandidacy fails', async () => {
    const consoleSpy = vi.spyOn(console, 'error').mockImplementation(() => {});
    mockCandidateService.checkCandidacy.mockReturnValue(throwError(() => new Error('401')));

    await component.checkCandidacy();

    expect(component.isCandidate()).toBe(false);
    expect(consoleSpy).toHaveBeenCalled();
    consoleSpy.mockRestore();
  });

  it('starts with the mobile menu closed and toggles it', () => {
    expect(component.isMenuOpen()).toBe(false);
    component.toggleMenu();
    expect(component.isMenuOpen()).toBe(true);
    component.toggleMenu();
    expect(component.isMenuOpen()).toBe(false);
  });

  it('closes the menu when open or navigates to /dashboard when closed', () => {
    component.isMenuOpen.set(true);
    component.closeMenuOrNavDashboard();
    expect(component.isMenuOpen()).toBe(false);
    expect(router.navigate).not.toHaveBeenCalled();

    component.closeMenuOrNavDashboard();
    expect(router.navigate).toHaveBeenCalledWith(['/dashboard']);
  });

  it('forces the menu closed when closeMenu is called', () => {
    component.isMenuOpen.set(true);
    component.closeMenu();
    expect(component.isMenuOpen()).toBe(false);
  });

  it('closes menu, logs out, and navigates to /login', () => {
    component.isMenuOpen.set(true);

    component.logout();

    expect(component.isMenuOpen()).toBe(false);
    expect(mockAuthService.logout).toHaveBeenCalledOnce();
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });

  it('toggles the menu when the hamburger button is clicked in the DOM', () => {
    const button = fixture.debugElement.query(By.css('.mobile-toggle'));
    const clickEvent = { button: 0, preventDefault: vi.fn() };

    button.triggerEventHandler('click', clickEvent);
    expect(component.isMenuOpen()).toBe(true);

    button.triggerEventHandler('click', clickEvent);
    expect(component.isMenuOpen()).toBe(false);
  });

  it('closes the menu when a navigation link is clicked in the DOM', async () => {
    component.isMenuOpen.set(true);
    fixture.detectChanges();

    const clickEvent = {
      button: 0,
      preventDefault: vi.fn(),
      ctrlKey: false,
      metaKey: false,
      shiftKey: false,
    };

    const link = fixture.debugElement.query(By.css('a[routerLink="/dashboard"]'));
    link.triggerEventHandler('click', clickEvent);

    expect(component.isMenuOpen()).toBe(false);
    await fixture.whenStable();
  });
});
