import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { TestBed } from '@angular/core/testing';
import { MatPaginatorHarness } from '@angular/material/paginator/testing';
import { Pagination } from './table';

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
