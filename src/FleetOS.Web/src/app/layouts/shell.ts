import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatSidenav, MatSidenavContainer, MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatTooltipModule } from '@angular/material/tooltip';
import {
  NavigationEnd,
  NavigationSkipped,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { filter, finalize, map, startWith } from 'rxjs';
import { Authorization } from '../core/access';
import { readError } from '../core/api';
import type { ResourceLink } from '../core/models/navigation.model';
import { navSections, resourceGroups, resourceLinks } from '../core/navigation';
import { SessionService } from '../core/session';
import { Brand, Notifications, readableLabel } from '../shared/ui';
import type { Breadcrumb } from './models/shell.model';
import { LayoutViewport } from './responsive-layout';
import { ThemeControl } from './theme-control';

const navigationIcons: Record<string, string> = {
  'layout-dashboard': 'dashboard',
  'car-front': 'local_shipping',
  users: 'group',
  route: 'route',
  wrench: 'build',
  building: 'business',
  wallet: 'account_balance_wallet',
  'chart-no-axes-column-increasing': 'bar_chart',
  shield: 'shield',
  settings: 'settings',
  sparkles: 'auto_awesome',
};

const shortcutPaths = ['/overview', '/fleet', '/dispatch'];
const shortcutPages = ['/overview', '/fleet/vehicles', '/dispatch/trips'];

@Component({
  selector: 'app-shell',
  imports: [
    Brand,
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
    MatSidenavModule,
    MatToolbarModule,
    MatTooltipModule,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
    ThemeControl,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './shell.html',
})
export class Shell {
  protected readonly session = inject(SessionService);
  protected readonly viewport = inject(LayoutViewport);
  protected readonly roleLabel = readableLabel;
  private readonly router = inject(Router);
  private readonly authorization = inject(Authorization);
  private readonly notifications = inject(Notifications);
  private readonly injector = inject(Injector);
  private readonly main = viewChild<ElementRef<HTMLElement>>('main');
  private readonly drawer = viewChild(MatSidenav);
  private readonly drawerContainer = viewChild(MatSidenavContainer);
  private readonly preferCompact = signal<boolean | null>(null);
  protected readonly mobileOpen = signal(false);
  protected readonly collapsed = computed(
    () => !this.viewport.mobile() && (this.preferCompact() ?? this.viewport.tablet()),
  );
  protected readonly signingOut = signal(false);
  protected readonly year = new Date().getFullYear();
  protected readonly nav = computed(() =>
    navSections
      .map((group) => ({
        ...group,
        items: group.items
          .filter((item) => this.authorization.allows(item.access))
          .map((item) => ({
            ...item,
            icon: navigationIcons[item.icon] ?? 'circle',
            children: resourceLinks.filter(
              (resource) =>
                '/' + resource.group === item.path &&
                resource.title !== item.title &&
                this.authorization.has(resource.permission),
            ),
          })),
      }))
      .filter((group) => group.items.length),
  );
  private readonly currentLocation = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      startWith(null),
      map(() => ({ path: this.router.url.split(/[?#]/, 1)[0], crumbs: this.crumbs() })),
    ),
    { requireSync: true },
  );
  protected readonly breadcrumbs = computed(() => this.currentLocation().crumbs);
  protected readonly shortcuts = computed(() => {
    if (!this.viewport.mobile() || !shortcutPages.includes(this.currentLocation().path)) return [];
    return this.nav().flatMap((section) =>
      section.items.filter((item) => shortcutPaths.includes(item.path)),
    );
  });
  protected readonly initials = computed(() => {
    const email = this.session.user()?.email ?? '';
    return email
      .split('@')[0]
      .split(/[._+-]/)
      .map((part) => part[0])
      .filter(Boolean)
      .slice(0, 2)
      .join('')
      .toUpperCase();
  });

  constructor() {
    effect(() => {
      if (!this.viewport.mobile()) this.mobileOpen.set(false);
    });
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd || event instanceof NavigationSkipped),
        takeUntilDestroyed(),
      )
      .subscribe((event) => {
        const drawer = this.drawer();
        if (this.viewport.mobile() && drawer?.opened) {
          this.mobileOpen.set(false);
          void drawer.close().then(() => this.focusMain());
        } else if (event instanceof NavigationEnd) {
          this.focusMain();
        }
      });
  }

  protected toggleRail(): void {
    this.preferCompact.set(!this.collapsed());
    afterNextRender(() => this.drawerContainer()?.updateContentMargins(), {
      injector: this.injector,
    });
  }

  protected openNavigation(event: Event): void {
    if (event.currentTarget instanceof HTMLButtonElement) {
      event.currentTarget.focus({ preventScroll: true });
    }
    this.mobileOpen.set(true);
  }

  protected drawerClosing(): void {
    if (this.viewport.mobile()) this.mobileOpen.set(false);
  }

  protected signOut(): void {
    if (this.signingOut()) return;
    this.signingOut.set(true);
    this.session
      .logout()
      .pipe(finalize(() => this.signingOut.set(false)))
      .subscribe({
        next: () => void this.router.navigateByUrl('/login', { replaceUrl: true }),
        error: (error) =>
          this.notifications.show(
            readError(error, 'Could not sign out. Please try again.').message,
            true,
          ),
      });
  }

  private focusMain(): void {
    this.main()?.nativeElement.focus({ preventScroll: true });
  }

  private crumbs(): Breadcrumb[] {
    const crumbs: Breadcrumb[] = [];
    let node = this.router.routerState.snapshot.root.firstChild;
    let path = '';
    while (node) {
      const { data, url } = node;
      const item = data['resource'] as ResourceLink | undefined;
      path += url.length ? '/' + url.map((segment) => segment.path).join('/') : '';
      const group = resourceGroups.find((group) => group.key === data['group']);
      if (group && group.title !== item?.title)
        crumbs.push({ title: group.title, url: '/' + group.key });
      if (item) crumbs.push({ title: item.title, url: '/' + data['group'] + '/' + item.key });
      if (data['crumb']) crumbs.push({ title: data['crumb'], url: path });
      node = node.firstChild;
    }
    return crumbs;
  }
}
