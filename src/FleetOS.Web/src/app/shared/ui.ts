import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  Injectable,
  input,
  output,
  TemplateRef,
  ViewContainerRef,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { MatDialog, MatDialogModule, MatDialogState } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatSnackBar } from '@angular/material/snack-bar';
import { defer, filter, finalize, map, type Observable } from 'rxjs';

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
      @if (!compact()) {
        <span class="brand-name">FleetOS</span>
      }
    </span>
  `,
})
export class Brand {
  readonly compact = input(false);
}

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
  selector: 'app-metric-card',
  imports: [MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'card kpi-card' },
  template: `
    @if (icon()) {
      <span class="kpi-icon"><mat-icon [fontIcon]="icon()" aria-hidden="true" /></span>
    }
    <h2 class="kpi-label">{{ label() }}</h2>
    <p class="kpi-value">{{ value() }}</p>
    @if (note()) {
      <p class="kpi-note">{{ note() }}</p>
    }
  `,
})
export class MetricCard {
  readonly label = input.required<string>();
  readonly value = input.required<string>();
  readonly icon = input('');
  readonly note = input('');
}

@Component({
  selector: 'app-state',
  imports: [MatButtonModule, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="empty-state" [attr.role]="kind() === 'error' ? 'alert' : 'status'">
      <span class="state-icon"><mat-icon [fontIcon]="icon()" aria-hidden="true" /></span>
      <h3>{{ title() }}</h3>
      @if (message()) {
        <p>{{ message() }}</p>
      }
      @if (retryable()) {
        <button mat-stroked-button type="button" (click)="retry.emit()">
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
    return { empty: 'inbox', error: 'error', locked: 'shield' }[this.kind()];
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
  imports: [MatChipsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <mat-chip-set class="fleet-status" [attr.data-tone]="tone()">
      <mat-chip disableRipple>{{ label() }}</mat-chip>
    </mat-chip-set>
  `,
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
  imports: [MatButtonModule, MatDialogModule, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <ng-template #content>
      <header class="modal-header">
        <h2 mat-dialog-title>{{ title() }}</h2>
        <button
          mat-icon-button
          type="button"
          aria-label="Close dialog"
          [disabled]="busy()"
          (click)="dismiss()"
        >
          <mat-icon aria-hidden="true">close</mat-icon>
        </button>
      </header>
      <mat-dialog-content class="modal-body"><ng-content /></mat-dialog-content>
    </ng-template>
  `,
})
export class Modal {
  private readonly content = viewChild.required<TemplateRef<unknown>>('content');
  readonly title = input.required<string>();
  readonly busy = input(false);
  readonly fullScreenOnMobile = input(false);
  readonly dismissed = output<void>();

  constructor() {
    const dialogs = inject(MatDialog);
    const viewContainerRef = inject(ViewContainerRef);
    const destroy = inject(DestroyRef);
    afterNextRender(() => {
      const dialog = dialogs.open(this.content(), {
        viewContainerRef,
        autoFocus: 'first-heading',
        restoreFocus: true,
        disableClose: true,
        width: '36rem',
        maxWidth: 'calc(100vw - 2rem)',
        maxHeight: 'calc(100dvh - 2rem)',
        backdropClass: 'fleet-overlay-backdrop',
        panelClass: this.fullScreenOnMobile()
          ? ['fleet-dialog-panel', 'fleet-dialog-form']
          : 'fleet-dialog-panel',
      });
      dialog.keydownEvents()
        .pipe(filter((event) => event.key === 'Escape'), takeUntilDestroyed(destroy))
        .subscribe((event) => {
          event.preventDefault();
          this.dismiss();
        });
      destroy.onDestroy(() => dialog.close());
    });
  }

  protected dismiss(): void {
    if (!this.busy()) {
      this.dismissed.emit();
    }
  }
}

@Component({
  selector: 'app-discard-changes-dialog',
  imports: [MatButtonModule, MatDialogModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="modal-header">
      <h2 mat-dialog-title>Discard unsaved changes?</h2>
    </header>
    <mat-dialog-content class="discard-message">
      Your changes to this record will be lost.
    </mat-dialog-content>
    <mat-dialog-actions align="end" class="discard-actions">
      <button mat-stroked-button class="discard-keep-editing" type="button" [mat-dialog-close]="false">
        Keep editing
      </button>
      <button mat-flat-button class="material-danger" type="button" [mat-dialog-close]="true">
        Discard changes
      </button>
    </mat-dialog-actions>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      min-block-size: 0;
      --discard-padding: clamp(1rem, 5vw, 1.5rem);
    }
    .modal-header {
      padding: var(--discard-padding) var(--discard-padding) 0;
      border-block-end: 0;
    }
    .discard-message {
      padding: var(--space-3) var(--discard-padding) var(--space-5);
    }
    .discard-actions {
      gap: var(--space-2) var(--space-3);
      padding: 0 var(--discard-padding) var(--discard-padding);
    }
    .discard-actions button + button { margin-inline-start: 0; }
  `,
})
class DiscardChangesDialog {}

@Injectable({ providedIn: 'root' })
export class Notifications {
  private readonly snackbar = inject(MatSnackBar);
  private readonly dialogs = inject(MatDialog);

  show(text: string, error = false): void {
    this.snackbar.open(text, 'Dismiss', {
      duration: error ? 12000 : 6000,
      horizontalPosition: 'center',
      panelClass: error ? ['fleet-snackbar', 'fleet-snackbar-error'] : 'fleet-snackbar',
    });
  }

  confirmDiscard(): Observable<boolean> {
    return defer(() => {
      const ref = this.dialogs.open<DiscardChangesDialog, void, boolean>(DiscardChangesDialog, {
        width: '30rem',
        maxWidth: 'calc(100vw - 2rem)',
        maxHeight: 'calc(100dvh - 2rem)',
        autoFocus: '.discard-keep-editing',
        restoreFocus: true,
        closeOnNavigation: false,
        backdropClass: 'fleet-overlay-backdrop',
        panelClass: 'fleet-dialog-panel',
      });
      return ref.afterClosed().pipe(
        map((discard) => discard === true),
        finalize(() => {
          if (ref.getState() === MatDialogState.OPEN) ref.close(false);
        }),
      );
    });
  }
}
