import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { Notifications } from './ui';

describe('Discard changes snackbar', () => {
  const snackbar = 'app-discard-changes-snack-bar';

  it.each([
    ['Keep editing', false],
    ['Discard', true],
  ])('resolves to the choice made with %s', async (label, discard) => {
    const decision = firstValueFrom(TestBed.inject(Notifications).confirmDiscard());
    TestBed.tick();

    const buttons = document.querySelectorAll<HTMLButtonElement>(`${snackbar} button`);
    const button = Array.from(buttons).find((action) => action.textContent.trim() === label);
    expect(button).toBeDefined();
    button!.click();

    await expect(decision).resolves.toBe(discard);
  });

  it('dismisses the snackbar when the caller stops waiting for a choice', async () => {
    const result = vi.fn();
    const subscription = TestBed.inject(Notifications).confirmDiscard().subscribe(result);
    expect(document.querySelector(snackbar)).toBeTruthy();

    subscription.unsubscribe();

    await vi.waitFor(() => expect(document.querySelector(snackbar)).toBeNull());
    expect(result).not.toHaveBeenCalled();
  });
});
