import { CdkTrapFocus } from '@angular/cdk/a11y';
import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  Injectable,
  input,
  output,
  signal,
  TemplateRef,
  ViewContainerRef,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import {
  MatSnackBar,
  MatSnackBarAction,
  MatSnackBarActions,
  MatSnackBarLabel,
  MatSnackBarRef,
} from '@angular/material/snack-bar';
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
  selector: 'app-discard-changes-snack-bar',
  imports: [CdkTrapFocus, MatButtonModule, MatSnackBarAction, MatSnackBarActions, MatSnackBarLabel],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(keydown.escape)': 'cancel($event)' },
  template: `
    <div matSnackBarLabel>Discard your unsaved changes?</div>
    <div matSnackBarActions cdkTrapFocus [cdkTrapFocusAutoCapture]="opened()">
      <button mat-button matSnackBarAction type="button" cdkFocusInitial (click)="cancel()">
        Keep editing
      </button>
      <button mat-button matSnackBarAction type="button" (click)="ref.dismissWithAction()">
        Discard
      </button>
    </div>
  `,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
    }
    [matSnackBarLabel] { flex: 1 1 12rem; }
    [matSnackBarActions] { margin-inline-start: auto; }
  `,
})
class DiscardChangesSnackBar {
  protected readonly ref = inject<MatSnackBarRef<DiscardChangesSnackBar>>(MatSnackBarRef);
  protected readonly opened = signal(false);

  constructor() {
    this.ref.afterOpened().pipe(takeUntilDestroyed()).subscribe(() => this.opened.set(true));
  }

  protected cancel(event?: Event): void {
    event?.preventDefault();
    event?.stopPropagation();
    this.ref.dismiss();
  }
}

@Injectable({ providedIn: 'root' })
export class Notifications {
  private readonly snackbar = inject(MatSnackBar);

  show(text: string, error = false): void {
    this.snackbar.open(text, 'Dismiss', {
      duration: error ? 12000 : 6000,
      horizontalPosition: 'end',
      panelClass: error ? ['fleet-snackbar', 'fleet-snackbar-error'] : 'fleet-snackbar',
    });
  }

  confirmDiscard(): Observable<boolean> {
    return defer(() => {
      const ref = this.snackbar.openFromComponent(DiscardChangesSnackBar, {
        duration: 0,
        horizontalPosition: 'end',
        panelClass: 'fleet-snackbar',
      });
      return ref.afterDismissed().pipe(
        map(({ dismissedByAction }) => dismissedByAction),
        finalize(() => ref.dismiss()),
      );
    });
  }
}
