import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import type { TrendSeries } from './models/finance-trend.model';
import type { DataRow } from './models/records.model';
import { column, valueLabel } from './records';

export const revenueSeries: readonly TrendSeries[] = [
  { key: 'amount', label: 'Revenue', color: 'var(--color-chart-1)' },
];

export const financeSeries: readonly TrendSeries[] = [
  { key: 'revenue', label: 'Revenue', color: 'var(--color-chart-1)' },
  { key: 'expense', label: 'Expenses', color: 'var(--color-chart-3)' },
  { key: 'profit', label: 'Profit', color: 'var(--color-chart-4)' },
];

@Component({
  selector: 'app-finance-trend',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <figure class="finance-trend">
      <figcaption class="finance-legend" aria-label="Chart legend">
        @for (series of series(); track series.key) {
          <span><i [style.background]="series.color" aria-hidden="true"></i>{{ series.label }}</span>
        }
      </figcaption>
      <svg
        class="finance-plot"
        viewBox="0 0 480 132"
        preserveAspectRatio="none"
        role="img"
        [attr.aria-label]="label() + '. Exact values are in the following table.'"
      >
        <path class="chart-grid" d="M0 8H480 M0 46H480 M0 84H480 M0 122H480" />
        <line class="finance-baseline" x1="0" x2="480" [attr.y1]="plot().baseline" [attr.y2]="plot().baseline" />
        @for (bar of plot().bars; track bar.id) {
          <rect [attr.x]="bar.x" [attr.y]="bar.y" [attr.width]="bar.width" [attr.height]="bar.height"
            [style.fill]="bar.color" rx="2">
            <title>{{ bar.label }} {{ bar.amount }}</title>
          </rect>
        }
      </svg>
      <div class="finance-months" [style.--month-count]="months().length" aria-hidden="true">
        @for (month of months(); track month.id) {
          <span>{{ month['monthLabel'] }}</span>
        }
      </div>
    </figure>
  `,
  styles: `
    :host { display: block; min-inline-size: 0; }
    .finance-trend { display: grid; gap: var(--space-3); margin: 0; }
    .finance-legend { display: flex; flex-wrap: wrap; gap: var(--space-2) var(--space-4); }
    .finance-legend span { display: inline-flex; gap: var(--space-2); align-items: center; font-size: var(--text-sm); }
    .finance-legend i { inline-size: var(--space-3); block-size: var(--space-3); border-radius: var(--radius-sm); }
    .finance-plot { display: block; inline-size: 100%; block-size: clamp(7rem, 16vw, 12rem); }
    .finance-baseline { stroke: var(--color-input-border); vector-effect: non-scaling-stroke; }
    .finance-months { display: grid; grid-template-columns: repeat(var(--month-count), minmax(0, 1fr));
      text-align: center; color: var(--color-muted); font-size: var(--text-xs); line-height: 1.3; }
    .finance-months span { padding-inline: var(--space-1); }
  `,
})
export class FinanceTrend {
  readonly rows = input.required<readonly DataRow[]>();
  readonly series = input.required<readonly TrendSeries[]>();
  readonly label = input.required<string>();
  protected readonly months = computed(() => this.rows().slice(-6));
  protected readonly plot = computed(() => {
    const months = this.months();
    const series = this.series();
    const values = months.flatMap((month) => series.map((item) => Number(month[item.key] ?? 0)));
    const min = Math.min(0, ...values);
    const max = Math.max(0, ...values);
    const scale = (value: number) => 122 - ((value - min) * 114) / (max - min || 1);
    const baseline = scale(0);
    const slot = 480 / Math.max(1, months.length);
    const width = Math.min(25, slot / (series.length + 1.5));
    const bars = months.flatMap((month, index) =>
      series.map((item, offset) => {
        const value = Number(month[item.key] ?? 0);
        return {
          id: month.id + '-' + item.key,
          label: `${month['monthLabel']} ${item.label}`,
          amount: valueLabel(value, column('amount', 'Amount', 'money')),
          x: slot * (index + 0.5) + (offset - series.length / 2) * width,
          y: Math.min(scale(value), baseline),
          width: width * 0.86,
          height: Math.abs(scale(value) - baseline),
          color: item.color,
        };
      }),
    );
    return { bars, baseline };
  });
}
