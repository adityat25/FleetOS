import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { LucideDynamicIcon } from '@lucide/angular';

@Component({
  selector: 'app-error-page',
  imports: [LucideDynamicIcon, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="error-page">
      <section class="card empty-state">
        <span class="state-icon">
          <svg
            class="ui-icon"
            [lucideIcon]="forbidden ? 'shield' : 'inbox'"
            [size]="22"
            aria-hidden="true"
          />
        </span>
        <h1>{{ forbidden ? '403 · Access denied' : '404 · Page not found' }}</h1>
        <p>
          {{
            forbidden
              ? 'Your current role does not grant access to this page.'
              : 'Check the address or return to the fleet overview.'
          }}
        </p>
        <a class="button" routerLink="/overview">Back to overview</a>
      </section>
    </div>
  `,
})
export class ErrorPage {
  protected readonly forbidden = inject(ActivatedRoute).snapshot.data['forbidden'] === true;
}
