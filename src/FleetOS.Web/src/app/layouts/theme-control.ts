import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ThemeService } from '../core/theme';

@Component({
  selector: 'app-theme-control',
  imports: [MatButtonModule, MatIconModule, MatMenuModule, MatTooltipModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button
      mat-icon-button
      type="button"
      aria-label="Appearance"
      matTooltip="Appearance"
      [matMenuTriggerFor]="appearance"
    >
      <mat-icon>{{ theme.dark() ? 'dark_mode' : 'light_mode' }}</mat-icon>
    </button>

    <mat-menu #appearance="matMenu" aria-label="Appearance">
      @for (option of options; track option.value) {
        <button
          mat-menu-item
          type="button"
          role="menuitemradio"
          [attr.aria-checked]="theme.preference() === option.value"
          (click)="theme.setPreference(option.value)"
        >
          <mat-icon>{{ option.icon }}</mat-icon>
          {{ option.label }}
          @if (theme.preference() === option.value) {
            <mat-icon class="selected-theme">check</mat-icon>
          }
        </button>
      }
    </mat-menu>
  `,
  styles: `
    :host { display: inline-flex; }
    button[mat-icon-button] { min-inline-size: var(--control-height); min-block-size: var(--control-height); }
    .selected-theme { margin: 0 0 0 var(--space-3); }
  `,
})
export class ThemeControl {
  protected readonly theme = inject(ThemeService);
  protected readonly options = [
    { value: 'system', label: 'System', icon: 'computer' },
    { value: 'light', label: 'Light', icon: 'light_mode' },
    { value: 'dark', label: 'Dark', icon: 'dark_mode' },
  ] as const;
}
