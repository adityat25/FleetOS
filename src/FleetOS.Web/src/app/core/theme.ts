import { computed, DestroyRef, DOCUMENT, inject, Injectable, signal } from '@angular/core';
import type { ThemePreference } from './models/theme.model';

const storageKey = 'fleetos-theme';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly document = inject(DOCUMENT);
  private readonly window = this.document.defaultView;
  private readonly media = this.window?.matchMedia?.('(prefers-color-scheme: dark)');
  private readonly systemDark = signal(this.media?.matches ?? false);
  private readonly selected = signal<ThemePreference>(this.restore());
  readonly preference = this.selected.asReadonly();
  readonly dark = computed(() =>
    this.preference() === 'system' ? this.systemDark() : this.preference() === 'dark',
  );

  constructor() {
    const systemChanged = (event: MediaQueryListEvent) => {
      this.systemDark.set(event.matches);
      this.apply();
    };
    this.media?.addEventListener('change', systemChanged);
    inject(DestroyRef).onDestroy(() => this.media?.removeEventListener('change', systemChanged));
    this.apply();
  }

  setPreference(preference: ThemePreference): void {
    this.selected.set(preference);
    this.apply();
    try {
      this.window?.localStorage.setItem(storageKey, preference);
    } catch {
      // Apply the selection for the current page when browser storage is unavailable.
    }
  }

  private restore(): ThemePreference {
    try {
      const saved = this.window?.localStorage.getItem(storageKey);
      if (saved === 'light' || saved === 'dark') return saved;
    } catch {
      return 'system';
    }
    return 'system';
  }

  private apply(): void {
    this.document.documentElement.dataset['theme'] = this.dark() ? 'dark' : 'light';
  }
}
