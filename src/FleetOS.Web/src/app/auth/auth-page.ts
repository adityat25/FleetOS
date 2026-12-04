import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { readError } from '../core/api';
import { SessionService } from '../core/session';
import { LayoutViewport } from '../layouts/responsive-layout';
import { ThemeControl } from '../layouts/theme-control';
import { Brand } from '../shared/ui';

@Component({
  selector: 'app-auth-page',
  imports: [
    Brand,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    ReactiveFormsModule,
    RouterLink,
    ThemeControl,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './auth-page.html',
  styleUrl: './auth-page.scss',
})
export class AuthPage {
  private readonly session = inject(SessionService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly query = toSignal(this.route.queryParamMap);
  protected readonly viewport = inject(LayoutViewport);
  protected readonly setup = this.route.snapshot.data['setup'] === true;
  protected readonly loading = signal(false);
  protected readonly showPassword = signal(false);
  protected readonly error = signal('');
  protected readonly completed = signal(false);
  protected readonly notice = computed(() =>
    this.query()?.has('expired')
      ? 'Your session expired. Sign in to continue.'
      : this.query()?.has('unavailable')
        ? 'FleetOS could not verify your session. Please try again.'
        : '',
  );
  protected readonly year = new Date().getFullYear();

  protected readonly loginForm = this.fb.group({
    identifier: ['', [Validators.required, Validators.maxLength(254)]],
    password: ['', [Validators.required, Validators.maxLength(128)]],
  });
  protected readonly setupForm = this.fb.group({
    userId: [
      '',
      [Validators.required, Validators.pattern(/^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i)],
    ],
    token: ['', [Validators.required, Validators.maxLength(4096)]],
    password: ['', [Validators.required, Validators.minLength(12), Validators.maxLength(128)]],
  });
  protected readonly form = this.setup ? this.setupForm : this.loginForm;

  constructor() {
    if (!this.setup) {
      this.session
        .restore()
        .pipe(takeUntilDestroyed(this.destroy))
        .subscribe((status) => {
          if (status === 'authenticated') this.openWorkspace();
        });
    }
  }

  protected submit(): void {
    if (this.loading()) return;
    this.form.markAllAsTouched();
    this.error.set('');
    if (this.form.invalid) return;
    this.loading.set(true);
    const { identifier, password } = this.loginForm.getRawValue();
    const setup = this.setupForm.getRawValue();
    const request = this.setup
      ? this.session.setPassword(setup.userId.trim(), setup.token.trim(), setup.password)
      : this.session.login(identifier, password);
    request
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroy),
      )
      .subscribe({
        next: () => {
          this.form.reset();
          if (this.setup) this.completed.set(true);
          else this.openWorkspace();
        },
        error: (error) =>
          this.error.set(
            !this.setup && error instanceof HttpErrorResponse && error.status === 401
              ? 'Sign-in failed. Check your username or email and password, then try again.'
              : readError(
                  error,
                  this.setup
                    ? 'Could not set your password. Check the setup details.'
                    : 'Could not sign in. Please try again.',
                ).message,
          ),
      });
  }

  private openWorkspace(): void {
    const target = this.query()?.get('returnUrl');
    const safe =
      target && /^\/(?![/\\])/.test(target) && !/^\/(login|set-password)(?:[/?#;]|$)/i.test(target);
    void this.router.navigateByUrl(safe ? target : '/overview', { replaceUrl: true });
  }
}
