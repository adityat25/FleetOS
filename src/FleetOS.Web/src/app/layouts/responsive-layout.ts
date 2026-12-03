import { BreakpointObserver } from '@angular/cdk/layout';
import { computed, DOCUMENT, inject, Injectable } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';

@Injectable({ providedIn: 'root' })
export class LayoutViewport {
  private readonly document = inject(DOCUMENT);
  private readonly observer = inject(BreakpointObserver);
  private readonly styles = this.document.defaultView?.getComputedStyle(this.document.documentElement);
  private readonly tabletMin = this.query('--layout-tablet-min', '48rem');
  private readonly desktopMin = this.query('--layout-desktop-min', '64rem');
  private readonly state = toSignal(this.observer.observe([this.tabletMin, this.desktopMin]), {
    requireSync: true,
  });

  readonly mobile = computed(() => !this.state().breakpoints[this.tabletMin]);
  readonly tablet = computed(() => !this.mobile() && !this.state().breakpoints[this.desktopMin]);

  private query(token: string, fallback: string): string {
    const width = this.styles?.getPropertyValue(token).trim() || fallback;
    return `(min-width: ${width})`;
  }
}
