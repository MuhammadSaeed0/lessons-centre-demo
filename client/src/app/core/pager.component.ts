import { Component, computed, input, output } from '@angular/core';
import { PAGE_SIZE, clampPage, lastPage, pageRange } from './paging';
import { num } from './format';

/** شريط التصفح: بيقول بيعرض إيه من إيه، وبينقل بين الصفحات. */
@Component({
  selector: 'app-pager',
  standalone: true,
  template: `
    <div class="pager">
      <span class="muted">
        بيعرض {{ num(range().from) }}–{{ num(range().to) }} من {{ num(total()) }}
      </span>
      <div class="pager-actions">
        <button class="btn ghost small" type="button" [disabled]="safePage() <= 1" (click)="go(safePage() - 1)">السابق</button>
        <span class="pager-label">صفحة {{ num(safePage()) }} من {{ num(last()) }}</span>
        <button class="btn ghost small" type="button" [disabled]="safePage() >= last()" (click)="go(safePage() + 1)">التالي</button>
      </div>
    </div>
  `,
})
export class PagerComponent {
  readonly total = input(0);
  readonly page = input(1);
  readonly size = input(PAGE_SIZE);
  readonly pageChange = output<number>();

  readonly num = num;
  readonly last = computed(() => lastPage(this.total(), this.size()));
  readonly safePage = computed(() => clampPage(this.page(), this.total(), this.size()));
  readonly range = computed(() => pageRange(this.page(), this.total(), this.size()));

  go(page: number): void {
    const next = clampPage(page, this.total(), this.size());
    if (next !== this.safePage()) this.pageChange.emit(next);
  }
}
