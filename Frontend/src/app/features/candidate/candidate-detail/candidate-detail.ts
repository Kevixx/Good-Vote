import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { CandidateService } from '../../../core/services/candidate/candidate.service';
import { CandidateDto } from '../../../shared/dtos/candidacy-dto';
import { IconComponent } from '../../../shared/components/icon/icon';

@Component({
  selector: 'app-candidate-detail',
  standalone: true,
  imports: [TranslatePipe, IconComponent],
  templateUrl: './candidate-detail.html',
  styleUrls: ['./candidate-detail.scss'],
})
export class CandidateDetailComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private candidateService = inject(CandidateService);

  candidate = signal<CandidateDto | null>(null);
  isLoading = signal(true);
  notFound = signal(false);

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.notFound.set(true);
      this.isLoading.set(false);
      return;
    }

    this.candidateService.getCandidateById(id).subscribe({
      next: (data) => {
        this.candidate.set(data);
        this.isLoading.set(false);
      },
      error: () => {
        this.notFound.set(true);
        this.isLoading.set(false);
      },
    });
  }

  goBack(): void {
    this.router.navigate(['/dashboard']);
  }
}
