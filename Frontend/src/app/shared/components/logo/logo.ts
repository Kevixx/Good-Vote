import { Component, HostBinding, Input } from '@angular/core';
import { IconComponent } from '../icon/icon';

@Component({
  selector: 'app-logo',
  standalone: true,
  imports: [IconComponent],
  templateUrl: './logo.html',
  styleUrl: './logo.scss',
})
export class LogoComponent {
  @Input() height: string = 'var(--logo-height)';

  @HostBinding('style.--logo-size')
  get logoSize(): string {
    return this.height;
  }
}
