import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ThemeService } from './theme';

describe('FleetOS theme', () => {
  const storageKey = 'fleetos-theme';
  let themeDocument: Document;
  let mediaQuery: EventTarget & { matches: boolean };
  let stored: Map<string, string>;
  let storageUnavailable: boolean;

  beforeEach(() => {
    themeDocument = document.implementation.createHTMLDocument();
    mediaQuery = Object.assign(new EventTarget(), { matches: false });
    stored = new Map();
    storageUnavailable = false;
    const browser = {
      matchMedia: () => mediaQuery,
      get localStorage() {
        if (storageUnavailable) throw new DOMException('Access denied', 'SecurityError');
        return {
          getItem: (key: string) => stored.get(key) ?? null,
          setItem: (key: string, value: string) => stored.set(key, value),
        };
      },
    };
    Object.defineProperty(themeDocument, 'defaultView', { value: browser });
    TestBed.configureTestingModule({ providers: [{ provide: DOCUMENT, useValue: themeDocument }] });
  });

  function changeSystemTheme(dark: boolean): void {
    mediaQuery.matches = dark;
    mediaQuery.dispatchEvent(Object.assign(new Event('change'), { matches: dark }));
  }

  it.each(['light', 'dark'] as const)('restores and keeps the saved %s selection', (saved) => {
    stored.set(storageKey, saved);
    const theme = TestBed.inject(ThemeService);

    expect(theme.preference()).toBe(saved);
    expect(themeDocument.documentElement.dataset['theme']).toBe(saved);

    changeSystemTheme(saved === 'light');
    expect(themeDocument.documentElement.dataset['theme']).toBe(saved);
  });

  it('follows the system setting and persists changes to the selection', () => {
    mediaQuery.matches = true;
    const theme = TestBed.inject(ThemeService);
    expect(theme.preference()).toBe('system');
    expect(theme.dark()).toBe(true);
    expect(themeDocument.documentElement.dataset['theme']).toBe('dark');

    changeSystemTheme(false);
    expect(themeDocument.documentElement.dataset['theme']).toBe('light');

    theme.setPreference('dark');
    expect(stored.get(storageKey)).toBe('dark');
    expect(themeDocument.documentElement.dataset['theme']).toBe('dark');

    theme.setPreference('system');
    expect(stored.get(storageKey)).toBe('system');
    expect(themeDocument.documentElement.dataset['theme']).toBe('light');
  });

  it('applies a selection for the current page when storage is unavailable', () => {
    storageUnavailable = true;
    const theme = TestBed.inject(ThemeService);
    expect(theme.preference()).toBe('system');

    theme.setPreference('dark');

    expect(theme.preference()).toBe('dark');
    expect(themeDocument.documentElement.dataset['theme']).toBe('dark');
  });
});
