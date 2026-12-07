import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatCheckboxHarness } from '@angular/material/checkbox/testing';
import { MatPaginatorHarness } from '@angular/material/paginator/testing';
import { LayoutViewport } from '../layouts/responsive-layout';
import { Pagination, Table } from './table';

@Component({
  imports: [Table],
  template: `
    <app-table label="Vehicles" [rows]="rows()" [columns]="columns" [bulkActions]="bulk" [search]="search()" />
    <ng-template #bulk let-rows>{{ rows.length }} ready</ng-template>
  `,
})
class SelectableTable {
  readonly rows = signal([{ id: '1', name: 'Van' }, { id: '2', name: 'Truck' }]);
  readonly columns = [{ key: 'name', label: 'Name' }];
  readonly search = signal('');
}

describe('Table selection', () => {
  it('selects visible rows and clears the selection when the filter or page changes', async () => {
    TestBed.configureTestingModule({
      providers: [{ provide: LayoutViewport, useValue: { mobile: () => false, tablet: () => false } }],
    });
    const fixture = TestBed.createComponent(SelectableTable);
    fixture.detectChanges();
    const loader = TestbedHarnessEnvironment.loader(fixture);
    const [all, first] = await loader.getAllHarnesses(MatCheckboxHarness);

    await first.check();
    expect(await all.isIndeterminate()).toBe(true);
    await all.check();
    expect(fixture.nativeElement.textContent).toContain('2 ready');

    fixture.componentInstance.search.set('Van');
    fixture.detectChanges();
    expect(await all.isChecked()).toBe(false);
    await all.check();
    expect(fixture.nativeElement.textContent).toContain('1 ready');

    fixture.componentInstance.rows.set([{ id: '3', name: 'Van 2' }]);
    fixture.detectChanges();
    expect(await all.isChecked()).toBe(false);
    expect(fixture.nativeElement.textContent).not.toContain('ready');
  });
});

describe('Pagination', () => {
  it('preserves page size after loading and emits one-based page numbers', async () => {
    const render = (pageSize: number) => {
      const fixture = TestBed.createComponent(Pagination);
      fixture.componentRef.setInput('page', {
        items: [],
        pageNumber: 1,
        pageSize,
        totalRecords: 20,
        totalPages: Math.ceil(20 / pageSize),
      });
      fixture.detectChanges();
      const paginator = TestbedHarnessEnvironment.loader(fixture).getHarness(MatPaginatorHarness);
      return { fixture, paginator };
    };

    const initial = render(10);
    const sizes: number[] = [];
    initial.fixture.componentInstance.sizeChange.subscribe((size) => sizes.push(size));
    const paginator = await initial.paginator;
    const pages: number[] = [];
    initial.fixture.componentInstance.pageChange.subscribe((page) => pages.push(page));
    await paginator.goToNextPage();
    expect(pages).toEqual([2]);
    await paginator.setPageSize(20);
    expect(sizes).toEqual([20]);
    initial.fixture.destroy();

    const recreated = await render(sizes[0]).paginator;
    expect(await recreated.getRangeLabel()).toBe('1–20 of 20');
    expect(await recreated.getPageSize()).toBe(20);
    expect(await recreated.isNextPageDisabled()).toBe(true);
  });
});
