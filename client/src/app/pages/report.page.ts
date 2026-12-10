import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { WorkspaceService } from '../core/workspace.service';
import { BrandService } from '../core/brand.service';
import { MonthlyReport } from '../core/models';
import { money, monthLabel, num, shiftMonth, thisMonth } from '../core/format';

@Component({
  selector: 'app-report',
  standalone: true,
  templateUrl: './report.page.html',
})
export class ReportPage implements OnInit {
  private readonly workspace = inject(WorkspaceService);
  readonly brand = inject(BrandService);

  private readonly route = inject(ActivatedRoute);

  readonly month = signal(this.initialMonth());
  readonly report = signal<MonthlyReport | null>(null);
  readonly loading = signal(true);

  readonly money = money;
  readonly num = num;
  readonly monthLabel = monthLabel;

  /** الشهر بيجي من الرابط لو موجود: /billing?month=2026-11 */
  private initialMonth(): string {
    const fromUrl = this.route.snapshot.queryParamMap.get('month');
    return fromUrl && /^\d{4}-\d{2}$/.test(fromUrl) ? fromUrl : thisMonth();
  }

  ngOnInit(): void {
    void this.workspace.ready().then(() => this.load());
  }

  load(): void {
    this.loading.set(true);
    this.workspace.report(this.month()).subscribe({
      next: (report) => {
        this.report.set(report);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  shift(delta: number): void {
    this.month.set(shiftMonth(this.month(), delta));
    this.load();
  }

  print(): void {
    window.print();
  }
}
