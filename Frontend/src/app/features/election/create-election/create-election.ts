import { AfterViewInit, Component, inject, signal } from '@angular/core';
import {
  FormBuilder,
  FormsModule,
  ReactiveFormsModule,
  Validators,
  AbstractControl,
  ValidationErrors,
} from '@angular/forms';
import { Router } from '@angular/router';
import { ElectionService } from '../../../core/services/election/election.service';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { IconComponent } from '../../../shared/components/icon/icon';
import {
  COMMON_POSITIONS,
  ELECTION_SCOPES,
  ElectionScope,
} from '../../../shared/dtos/election-dto';

// Custom validator to check that End Date is after Start Date
function dateRangeValidator(control: AbstractControl): ValidationErrors | null {
  const start = control.get('startDate')?.value;
  const end = control.get('endDate')?.value;

  if (start && end && new Date(start) >= new Date(end)) {
    return { dateRangeInvalid: true };
  }
  return null;
}

@Component({
  selector: 'app-create-election',
  standalone: true,
  imports: [ReactiveFormsModule, FormsModule, TranslatePipe, IconComponent],
  templateUrl: './create-election.html',
  styleUrls: ['./create-election.scss'],
})
export class CreateElectionComponent implements AfterViewInit {
  pageReady = signal(false);

  private fb = inject(FormBuilder);
  private router = inject(Router);
  private electionService = inject(ElectionService);
  private translate = inject(TranslateService);

  readonly scopes = ELECTION_SCOPES;
  readonly suggestedPositions = COMMON_POSITIONS;

  isLoading = signal(false);
  errorMessage = signal('');
  selectedPositions = signal<string[]>([]);
  customPosition = '';

  electionForm = this.fb.group(
    {
      title: this.fb.nonNullable.control('', [
        Validators.required,
        Validators.minLength(5),
        Validators.maxLength(100),
      ]),
      description: this.fb.nonNullable.control('', [
        Validators.required,
        Validators.minLength(20),
        Validators.maxLength(500),
      ]),
      scope: this.fb.nonNullable.control<ElectionScope>('National', [Validators.required]),
      country: this.fb.nonNullable.control('', [Validators.maxLength(80)]),
      region: this.fb.nonNullable.control('', [Validators.maxLength(80)]),
      city: this.fb.nonNullable.control('', [Validators.maxLength(80)]),
      startDate: this.fb.nonNullable.control('', [Validators.required]),
      endDate: this.fb.nonNullable.control('', [Validators.required]),
    },
    { validators: dateRangeValidator },
  );

  ngAfterViewInit(): void {
    this.pageReady.set(true);
  }

  togglePosition(position: string): void {
    this.selectedPositions.update((current) =>
      current.includes(position)
        ? current.filter((p) => p !== position)
        : [...current, position],
    );
  }

  addCustomPosition(): void {
    const trimmed = this.customPosition.trim();
    if (!trimmed) return;

    const exists = this.selectedPositions().some(
      (p) => p.toLowerCase() === trimmed.toLowerCase(),
    );
    if (!exists) {
      this.selectedPositions.update((current) => [...current, trimmed]);
    }
    this.customPosition = '';
  }

  removePosition(position: string): void {
    this.selectedPositions.update((current) => current.filter((p) => p !== position));
  }

  onSubmit() {
    if (this.electionForm.invalid) return;

    this.isLoading.set(true);
    this.errorMessage.set('');

    const formData = this.electionForm.getRawValue();
    this.electionForm.disable();

    this.electionService
      .createElection({
        ...formData,
        country: formData.country || undefined,
        region: formData.region || undefined,
        city: formData.city || undefined,
        positions: this.selectedPositions(),
      })
      .subscribe({
        next: () => {
          this.isLoading.set(false);
          this.router.navigate(['/dashboard']);
        },
        error: (err) => {
          this.errorMessage.set(
            err.error?.message ||
              this.translate.instant('ELECTION.CREATE_ELECTION.MESSAGES.ERROR_GENERIC'),
          );
          this.isLoading.set(false);
          this.electionForm.enable();
        },
      });
  }

  onClose() {
    this.router.navigate(['/dashboard']);
  }
}
