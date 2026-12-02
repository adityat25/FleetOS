import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { LucideDynamicIcon } from '@lucide/angular';
import { filter, finalize, map, startWith } from 'rxjs';
import { Authorization } from '../core/access';
import { readError } from '../core/api';
import { navSections, ResourceLink, resourceGroups, resourceLinks } from '../core/navigation';
import { SessionService } from '../core/session';
import { Brand, Notifications, readableLabel } from '../shared/ui';

@Component({
  selector: 'app-shell',
  imports: [Brand, LucideDynamicIcon, NgTemplateOutlet, RouterLink, RouterLinkActive, RouterOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './shell.html',
})
export class Shell {
  protected readonly session = inject(SessionService);
  protected readonly roleLabel = readableLabel;
  private readonly router = inject(Router);
  private readonly authorization = inject(Authorization);
  private readonly notifications = inject(Notifications);
  protected readonly main = viewChild<ElementRef<HTMLElement>>('main');
  protected readonly collapsed = signal(false);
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
  protected readonly breadcrumbs = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      startWith(null),
      map(() => this.crumbs()),
    ),
    { initialValue: [] },
  );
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
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => {
        this.main()?.nativeElement.focus({ preventScroll: true });
      });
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

  private crumbs(): { title: string; url?: string }[] {
    const crumbs: { title: string; url?: string }[] = [];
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
