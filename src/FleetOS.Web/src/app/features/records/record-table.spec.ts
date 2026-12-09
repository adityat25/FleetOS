import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { TestBed } from '@angular/core/testing';
import { MatMenuHarness } from '@angular/material/menu/testing';
import { provideRouter } from '@angular/router';
import { Authorization } from '../../core/access';
import { LayoutViewport } from '../../layouts/responsive-layout';
import { column } from '../../shared/records';
import { catalog } from './catalog';
import { RecordTable } from './record-table';

describe('Record table availability', () => {
  async function openActions(resource: 'vehicles' | 'payments', isActive: boolean) {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: Authorization, useValue: { has: () => true } },
        { provide: LayoutViewport, useValue: { mobile: () => false, tablet: () => false } },
      ],
    });
    const fixture = TestBed.createComponent(RecordTable);
    fixture.componentRef.setInput('config', catalog[resource]);
    fixture.componentRef.setInput('label', resource);
    fixture.componentRef.setInput('name', 'record');
    fixture.componentRef.setInput('endpoint', resource);
    fixture.componentRef.setInput('base', '/' + resource);
    fixture.componentRef.setInput('columns', [column('label', 'Record')]);
    fixture.componentRef.setInput('rows', [{ id: '123', label: 'Example record', isActive }]);
    fixture.detectChanges();

    const rowMenu = await TestbedHarnessEnvironment.loader(fixture)
      .getHarness(MatMenuHarness.with({ selector: '[aria-label="Actions for Example record"]' }));
    await rowMenu.open();
    const menu = await rowMenu.getItems();
    return {
      actions: await Promise.all(menu.map((item) => item.getText())),
      table: fixture.nativeElement.querySelector('table')?.textContent as string,
    };
  }

  it('offers restoration and displays archived status on a vehicle', async () => {
    const { actions, table } = await openActions('vehicles', false);
    expect(actions.some((action) => action.includes('Restore'))).toBe(true);
    expect(table).toContain('Archived');
  });

  it('omits availability actions and status on payment history', async () => {
    const { actions, table } = await openActions('payments', true);
    expect(actions.some((action) => /Archive|Restore|Activate|Deactivate/.test(action))).toBe(false);
    expect(table).not.toContain('Availability');
  });
});
