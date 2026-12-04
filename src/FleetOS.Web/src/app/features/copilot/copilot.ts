import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { finalize } from 'rxjs';
import { Api, readError } from '../../core/api';
import { PageHeader, State } from '../../shared/ui';
import type { Exchange } from './models/copilot.model';

@Component({
  selector: 'app-copilot',
  imports: [MatButtonModule, MatFormFieldModule, MatIconModule, MatInputModule, MatProgressBarModule, PageHeader, ReactiveFormsModule, State],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page-header title="Fleet Copilot" description="Ask for help with fleet operations." />
    <section class="card card-padding stack" aria-label="Fleet Copilot">
      @if (!messages().length) {
        <app-state
          title="Ask Fleet Copilot"
          message="Each question is sent independently. Include the context for your question."
        />
      }
      <div role="log" aria-label="Copilot messages" class="stack">
        @for (message of messages(); track message.id) {
          <article class="stack">
            <div class="message message-staff">
              <h3>You</h3>
              <p>{{ message.prompt }}</p>
            </div>
            @if (message.answer) {
              <div class="message">
                <h3>Fleet Copilot</h3>
                <p>{{ message.answer }}</p>
              </div>
            }
            @if (message.error) {
              <p class="alert alert-error" role="alert">{{ message.error }}</p>
            }
          </article>
        }
      </div>
      <form class="stack" (submit)="$event.preventDefault(); send()">
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>Your question</mat-label>
          <textarea matInput id="copilot-prompt" rows="3" [formControl]="prompt" required></textarea>
        </mat-form-field>
        @if (busy()) {
          <mat-progress-bar mode="indeterminate" aria-label="Waiting for Copilot" />
        }
        <div class="form-actions">
          <button mat-flat-button type="submit" [disabled]="busy() || !prompt.value.trim()">
            <mat-icon aria-hidden="true">send</mat-icon>
            {{ busy() ? 'Waiting for reply…' : 'Send question' }}
          </button>
        </div>
      </form>
    </section>
  `,
})
export class Copilot {
  private readonly api = inject(Api);
  private readonly destroy = inject(DestroyRef);
  protected readonly messages = signal<readonly Exchange[]>([]);
  protected readonly busy = signal(false);
  protected readonly prompt = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required],
  });
  private counter = 0;

  protected send(): void {
    const question = this.prompt.value.trim();
    if (!question || this.busy()) return;
    const id = ++this.counter;
    this.messages.update((messages) => [...messages, { id, prompt: question }]);
    this.prompt.reset();
    this.busy.set(true);
    this.api
      .sendJsonString('ai/chat', question)
      .pipe(
        takeUntilDestroyed(this.destroy),
        finalize(() => this.busy.set(false)),
      )
      .subscribe({
        next: (answer) =>
          this.update(id, { answer: answer || 'Fleet Copilot returned an empty reply.' }),
        error: (error) =>
          this.update(id, {
            error: readError(error, 'Fleet Copilot could not answer right now.').message,
          }),
      });
  }

  private update(id: number, data: Partial<Exchange>): void {
    this.messages.update((messages) =>
      messages.map((message) => (message.id === id ? { ...message, ...data } : message)),
    );
  }
}
