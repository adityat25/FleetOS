import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  Injectable,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { LucideDynamicIcon } from '@lucide/angular';

@Component({
  selector: 'app-brand',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="brand">
      <span class="brand-mark">
        <svg viewBox="0 0 48 48" width="34" height="34" aria-hidden="true">
          <path fill="currentColor" d="M11 29h8l10-13h8l-3 5h-3l-10 13H11zm2-9h10l-4 5h-6z" />
        </svg>
      </span>
      <span class="brand-name">FleetOS</span>
    </span>
  `,
})
export class Brand {}

@Component({
  selector: 'app-page-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="page-header">
      <div>
        <h1>{{ title() }}</h1>
        @if (description()) {
          <p>{{ description() }}</p>
        }
      </div>
      <ng-content />
    </header>
  `,
})
export class PageHeader {
  readonly title = input.required<string>();
  readonly description = input('');
}

@Component({
  selector: 'app-state',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="empty-state" [attr.role]="kind() === 'error' ? 'alert' : 'status'">
      <span class="state-icon"
        ><svg class="ui-icon" [lucideIcon]="icon()" [size]="22" aria-hidden="true"
      /></span>
      <h3>{{ title() }}</h3>
      @if (message()) {
        <p>{{ message() }}</p>
      }
      @if (retryable()) {
        <button type="button" class="button button-secondary" (click)="retry.emit()">
          Try again
        </button>
      }
      <ng-content />
    </div>
  `,
})
export class State {
  readonly title = input.required<string>();
  readonly message = input('');
  readonly kind = input<'empty' | 'error' | 'locked'>('empty');
  readonly retryable = input(false);
  readonly retry = output<void>();
  protected icon() {
    return { empty: 'inbox', error: 'circle-exclamation-point', locked: 'shield' }[this.kind()];
  }
}

@Component({
  selector: 'app-loading',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="skeletons" role="status">
      <span class="sr-only">{{ label() }}</span>
      <div class="skeleton" aria-hidden="true"></div>
      <div class="skeleton" aria-hidden="true"></div>
      <div class="skeleton" aria-hidden="true"></div>
    </div>
  `,
})
export class Loading {
  readonly label = input('Loading records');
}

export function readableLabel(value: string): string {
  return value
    .replace(/([a-z0-9])([A-Z])/g, '$1 $2')
    .replace(/([A-Z])([A-Z][a-z])/g, '$1 $2')
    .replace(/^./, (first) => first.toUpperCase());
}

@Component({
  selector: 'app-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<span class="badge" [attr.data-tone]="tone()">{{ label() }}</span>',
})
export class Badge {
  readonly text = input.required<string>();
  protected label = () => readableLabel(this.text());
  protected tone() {
    const value = this.label().toLowerCase();
    if (/^(available|active|current|completed|confirmed|paid|closed|enabled|valid)$/.test(value))
      return 'good';
    if (/^(on trip|in transit|planned|generated)$/.test(value)) return 'info';
    if (/^(pending|under maintenance|on leave|partially paid|due|partial)$/.test(value))
      return 'warning';
    if (/^(cancelled|disabled|breakdown|defaulted|overdue|expired|terminated)$/.test(value))
      return 'danger';
    return 'neutral';
  }
}

@Component({
  selector: 'app-modal',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <dialog #dialog class="modal" aria-labelledby="modal-title" (cancel)="dismiss($event)">
      <header class="modal-header">
        <h2 id="modal-title">{{ title() }}</h2>
        <button
          type="button"
          class="button button-quiet button-icon"
          aria-label="Close dialog"
          [disabled]="busy()"
          (click)="dismiss()"
        >
          <svg class="ui-icon" lucideIcon="x" [size]="19" aria-hidden="true" />
        </button>
      </header>
      <div class="modal-body"><ng-content /></div>
    </dialog>
  `,
})
export class Modal {
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  readonly title = input.required<string>();
  readonly busy = input(false);
  readonly dismissed = output<void>();

  constructor() {
    const destroy = inject(DestroyRef);
    afterNextRender(() => {
      const dialog = this.dialog().nativeElement;
      dialog.showModal();
      destroy.onDestroy(() => dialog.close());
    });
  }

  protected dismiss(event?: Event): void {
    event?.preventDefault();
    if (!this.busy()) {
      this.dismissed.emit();
    }
  }
}

@Injectable({ providedIn: 'root' })
export class Notifications {
  private id = 0;
  readonly messages = signal<readonly { id: number; text: string; error: boolean }[]>([]);

  show(text: string, error = false): void {
    const id = ++this.id;
    this.messages.update((messages) => [...messages.slice(-3), { id, text, error }]);
    setTimeout(() => this.dismiss(id), error ? 12000 : 6000);
  }

  dismiss(id: number): void {
    this.messages.update((messages) => messages.filter((message) => message.id !== id));
  }
}

@Component({
  selector: 'app-toasts',
  imports: [LucideDynamicIcon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toast-stack" aria-live="polite" aria-relevant="additions">
      @for (message of notifications.messages(); track message.id) {
        <div
          class="toast alert"
          [class.alert-error]="message.error"
          [class.alert-success]="!message.error"
        >
          <span>{{ message.text }}</span>
          <button
            type="button"
            class="button button-quiet button-icon"
            aria-label="Dismiss notification"
            (click)="notifications.dismiss(message.id)"
          >
            <svg class="ui-icon" lucideIcon="x" [size]="16" aria-hidden="true" />
          </button>
        </div>
      }
    </div>
  `,
})
export class Toasts {
  protected readonly notifications = inject(Notifications);
}
