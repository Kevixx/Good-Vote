import { Component, inject, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { AuthService } from '../../core/auth/auth.service';
import { ThemeService } from '../../core/services/theme.service';
import { LogoComponent } from '../../shared/components/logo/logo';
import { IconComponent } from '../../shared/components/icon/icon';

interface IntroCard {
  number: string;
  titleKey: string;
  descriptionKey: string;
}

interface SolutionPillar {
  tagKey: string;
  titleKey: string;
  descriptionKey: string;
  pointKeys: string[];
}

@Component({
  selector: 'app-intro',
  standalone: true,
  imports: [RouterLink, TranslatePipe, LogoComponent, IconComponent],
  templateUrl: './intro.html',
  styleUrls: ['./intro.scss'],
})
export class IntroComponent implements OnInit {
  private authService = inject(AuthService);
  private router = inject(Router);
  public themeService = inject(ThemeService);

  pageReady = signal(false);
  isAuthenticated = signal(false);

  readonly problems: IntroCard[] = [
    {
      number: '01',
      titleKey: 'INTRO.PROBLEM.ITEMS.FRAGMENTED_TITLE',
      descriptionKey: 'INTRO.PROBLEM.ITEMS.FRAGMENTED_DESC',
    },
    {
      number: '02',
      titleKey: 'INTRO.PROBLEM.ITEMS.FINANCE_TITLE',
      descriptionKey: 'INTRO.PROBLEM.ITEMS.FINANCE_DESC',
    },
    {
      number: '03',
      titleKey: 'INTRO.PROBLEM.ITEMS.ACCOUNTABILITY_TITLE',
      descriptionKey: 'INTRO.PROBLEM.ITEMS.ACCOUNTABILITY_DESC',
    },
  ];

  readonly pillars: SolutionPillar[] = [
    {
      tagKey: 'INTRO.SOLUTION.PILLARS.EQUITABLE_TAG',
      titleKey: 'INTRO.SOLUTION.PILLARS.EQUITABLE_TITLE',
      descriptionKey: 'INTRO.SOLUTION.PILLARS.EQUITABLE_DESC',
      pointKeys: [
        'INTRO.SOLUTION.PILLARS.EQUITABLE_POINT_1',
        'INTRO.SOLUTION.PILLARS.EQUITABLE_POINT_2',
        'INTRO.SOLUTION.PILLARS.EQUITABLE_POINT_3',
      ],
    },
    {
      tagKey: 'INTRO.SOLUTION.PILLARS.TRACKING_TAG',
      titleKey: 'INTRO.SOLUTION.PILLARS.TRACKING_TITLE',
      descriptionKey: 'INTRO.SOLUTION.PILLARS.TRACKING_DESC',
      pointKeys: [
        'INTRO.SOLUTION.PILLARS.TRACKING_POINT_1',
        'INTRO.SOLUTION.PILLARS.TRACKING_POINT_2',
        'INTRO.SOLUTION.PILLARS.TRACKING_POINT_3',
      ],
    },
  ];

  readonly steps: IntroCard[] = [
    {
      number: '01',
      titleKey: 'INTRO.HOW.STEP_1_TITLE',
      descriptionKey: 'INTRO.HOW.STEP_1_DESC',
    },
    {
      number: '02',
      titleKey: 'INTRO.HOW.STEP_2_TITLE',
      descriptionKey: 'INTRO.HOW.STEP_2_DESC',
    },
    {
      number: '03',
      titleKey: 'INTRO.HOW.STEP_3_TITLE',
      descriptionKey: 'INTRO.HOW.STEP_3_DESC',
    },
  ];

  async ngOnInit(): Promise<void> {
    try {
      const token = await this.authService.getToken();
      this.isAuthenticated.set(!!token);
    } catch {
      this.isAuthenticated.set(false);
    } finally {
      this.pageReady.set(true);
    }
  }

  navigatePrimary(): void {
    this.router.navigate([this.isAuthenticated() ? '/dashboard' : '/login']);
  }

  scrollToSection(sectionId: string): void {
    const element = document.getElementById(sectionId);
    if (element && typeof element.scrollIntoView === 'function') {
      element.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }
  }
}
