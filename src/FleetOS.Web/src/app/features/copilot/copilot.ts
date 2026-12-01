import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { LucideDynamicIcon } from '@lucide/angular';
import { finalize } from 'rxjs';
import { Api, readError } from '../../core/api';
import { PageHeader, State } from '../../shared/ui';

interface Exchange {
  id: number;
  prompt: string;
  answer?: string;
  error?: string;
}

@Component({
  selector: 'app-copilot',
  imports: [LucideDynamicIcon, PageHeader, ReactiveFormsModule, State],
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
        <div class="field">
          <label for="copilot-prompt">Your question</label>
          <textarea id="copilot-prompt" class="control" [formControl]="prompt" required></textarea>
        </div>
        <div class="form-actions">
          <button class="button" type="submit" [disabled]="busy() || !prompt.value.trim()">
            @if (busy()) {
              <span class="spinner" aria-hidden="true"></span>
            } @else {
              <svg class="ui-icon" lucideIcon="send" [size]="17" aria-hidden="true" />
            }
            {{ busy() ? 'Waiting for reply…' : 'Send question' }}
          </button>
        </div>
      </form>
    </section>
    <p class="small muted top-gap"><a href="/hangfire/">Open background jobs</a></p>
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
