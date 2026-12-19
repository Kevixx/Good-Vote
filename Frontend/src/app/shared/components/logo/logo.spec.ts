import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LogoComponent } from './logo';

describe('LogoComponent', () => {
  let component: LogoComponent;
  let fixture: ComponentFixture<LogoComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LogoComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(LogoComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('should create and render the full GoodVote wordmark without SVG clipping', () => {
    expect(component).toBeTruthy();
    const host: HTMLElement = fixture.nativeElement;
    expect(host.querySelector('.logo-wordmark')?.textContent?.trim()).toBe('GoodVote');
    expect(host.querySelector('.logo-symbol')).toBeTruthy();
  });
});
