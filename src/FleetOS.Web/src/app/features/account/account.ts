import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SessionService } from '../../core/session';
import { PageHeader, readableLabel } from '../../shared/ui';

@Component({
  selector: 'app-account',
  imports: [PageHeader, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page-header
      title="Account settings"
      description="Review your staff account and password options."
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
            <h2>Password</h2>
            <p>Use a one-time setup code issued by a FleetOS administrator.</p>
          </div>
          <div>
            <a class="button button-secondary" routerLink="/set-password"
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
  protected readonly roleLabel = readableLabel;
}
