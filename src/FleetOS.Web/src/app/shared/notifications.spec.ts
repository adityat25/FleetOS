import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { Notifications } from './ui';

describe('Notification placement', () => {
  it.each([false, true])('places the snackbar in the bottom-right when error is %s', (error) => {
    TestBed.inject(Notifications).show('FleetOS notification', error);
    TestBed.tick();

    const pane = document.querySelector<HTMLElement>('.cdk-overlay-pane:has(> .fleet-snackbar)');
    expect(pane).not.toBeNull();
    expect(pane!.parentElement?.style.justifyContent).toBe('flex-end');
    expect(pane!.parentElement?.style.alignItems).toBe('flex-end');
    expect(pane!.querySelector('.fleet-snackbar-error') !== null).toBe(error);
  });
});

describe('Discard changes dialog', () => {
  const dialog = 'app-discard-changes-dialog';

  it.each([
    ['Keep editing', false],
    ['Discard changes', true],
  ])('resolves to the choice made with %s', async (label, discard) => {
    const decision = firstValueFrom(TestBed.inject(Notifications).confirmDiscard());
    TestBed.tick();

    const buttons = document.querySelectorAll<HTMLButtonElement>(`${dialog} button`);
    const button = Array.from(buttons).find((action) => action.textContent.trim() === label);
    expect(button).toBeDefined();
    button!.click();

    await expect(decision).resolves.toBe(discard);
  });

  it('uses a responsive modal and treats Escape as keep editing', async () => {
    const decision = firstValueFrom(TestBed.inject(Notifications).confirmDiscard());
    TestBed.tick();

    const panel = document.querySelector<HTMLElement>('.fleet-dialog-panel');
    const container = panel?.querySelector<HTMLElement>('[role="dialog"]');
    expect(panel?.style.width).toBe('30rem');
    expect(panel?.style.maxWidth).toBe('calc(100vw - 2rem)');
    expect(panel?.style.maxHeight).toBe('calc(100dvh - 2rem)');
    expect(panel?.parentElement?.style.justifyContent).toBe('center');
    expect(panel?.parentElement?.style.alignItems).toBe('center');
    expect(document.querySelector('.fleet-overlay-backdrop')).toBeTruthy();
    await vi.waitFor(() => expect(document.activeElement?.textContent?.trim()).toBe('Keep editing'));

    const escape = new KeyboardEvent('keydown', { key: 'Escape', bubbles: true });
    Object.defineProperty(escape, 'keyCode', { value: 27 });
    container?.dispatchEvent(escape);

    await expect(decision).resolves.toBe(false);
  });

  it('dismisses the dialog when the caller stops waiting for a choice', async () => {
    const result = vi.fn();
    const subscription = TestBed.inject(Notifications).confirmDiscard().subscribe(result);
    expect(document.querySelector(dialog)).toBeTruthy();

    subscription.unsubscribe();

    await vi.waitFor(() => expect(document.querySelector(dialog)).toBeNull());
    expect(result).not.toHaveBeenCalled();
  });
});
