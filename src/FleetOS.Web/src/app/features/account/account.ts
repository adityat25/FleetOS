import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { SessionService } from '../../core/session';
import { ThemeService } from '../../core/theme';
import { PageHeader, readableLabel } from '../../shared/ui';

@Component({
  selector: 'app-account',
  imports: [MatButtonModule, MatFormFieldModule, MatSelectModule, PageHeader, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page-header
      title="Account settings"
      description="Manage your appearance preference and review your staff account."
    />
    @if (session.user(); as account) {
      <div class="stack">
        <section class="card card-padding stack">
          <h2>Staff profile</h2>
          <dl class="detail-grid">
            <div>
              <dt>Work email</dt>
              <dd>{{ account.email }}</dd>
            </div>
            <div>
              <dt>Role</dt>
              <dd>{{ roleLabel(account.role) }}</dd>
            </div>
          </dl>
        </section>
        <section class="card card-padding stack">
          <div class="card-title">
            <h2>Appearance</h2>
            <p>Choose how FleetOS looks on this browser.</p>
          </div>
          <mat-form-field appearance="outline" subscriptSizing="dynamic" class="max-w-xs">
            <mat-label>Theme</mat-label>
            <mat-select [value]="theme.preference()" (selectionChange)="theme.setPreference($event.value)">
              <mat-option value="system">System</mat-option>
              <mat-option value="light">Light</mat-option>
              <mat-option value="dark">Dark</mat-option>
            </mat-select>
          </mat-form-field>
        </section>
        <section class="card card-padding stack">
          <div class="card-title">
            <h2>Password</h2>
            <p>Use a one-time setup code issued by a FleetOS administrator.</p>
          </div>
          <div>
            <a mat-stroked-button routerLink="/set-password"
              >Set up or reset password</a
            >
          </div>
        </section>
      </div>
    }
  `,
})
export class Account {
  protected readonly session = inject(SessionService);
  protected readonly theme = inject(ThemeService);
  protected readonly roleLabel = readableLabel;
}
