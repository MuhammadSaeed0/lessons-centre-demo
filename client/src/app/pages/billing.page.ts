import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { WorkspaceService } from '../core/workspace.service';
import { BillingMonth, SubscriptionRow } from '../core/models';
import { money, monthLabel, num, shiftMonth, thisMonth } from '../core/format';
import { ToastService } from '../core/toast.service';

@Component({
  selector: 'app-billing',
  standalone: true,
  templateUrl: './billing.page.html',
})
export class BillingPage implements OnInit {
  private readonly workspace = inject(WorkspaceService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);

  readonly month = signal(this.initialMonth());
  readonly data = signal<BillingMonth | null>(null);
  readonly loading = signal(true);

  readonly paying = signal<SubscriptionRow | null>(null);
  readonly payAmount = signal(0);
  readonly payMethod = signal('Cash');
  readonly paySaving = signal(false);

  readonly money = money;
  readonly num = num;
  readonly monthLabel = monthLabel;

  readonly canEdit = computed(() => this.workspace.canEdit('payments'));

  readonly collectionRate = computed(() => {
    const d = this.data();
    if (!d || d.expected === 0) {
      return 0;
    }
    // نفس تقريب تقرير الشهر بالظبط، عشان الرقم يبقى واحد في كل الشاشات.
    return Math.round((d.collected / d.expected) * 1000) / 10;
  });

  /** آخر الدفعات المسجلة في الجلسة، عشان المسؤول يشوف اللي اتحصّل. */
  readonly recentPayments = computed(() => {
    const rows = this.data()?.rows ?? [];
    return rows
      .flatMap((row) => (row.payments ?? []).map((payment) => ({ ...payment, student: row.student })))
      .sort((a, b) => b.id - a.id)
      .slice(0, 6);
  });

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
    this.workspace.billing(this.month()).subscribe({
      next: (data) => {
        this.data.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  shift(delta: number): void {
    this.month.set(shiftMonth(this.month(), delta));
    this.load();
  }

  async generate(): Promise<void> {
    if (!this.canEdit()) return;
    try {
      const created = await this.workspace.generate(this.month());
      this.toast.show(created > 0 ? `اتولدت اشتراكات ${created} طالب` : 'كل الاشتراكات متولدة بالفعل');
      this.load();
    } catch (err) {
      this.toast.show(this.message(err, 'مش قادر أولّد الاشتراكات'));
    }
  }

  openPay(row: SubscriptionRow): void {
    this.paying.set(row);
    this.payAmount.set(row.remaining);
    this.payMethod.set('Cash');
  }

  closePay(): void {
    this.paying.set(null);
  }

  onAmount(event: Event): void {
    this.payAmount.set(Number((event.target as HTMLInputElement).value));
  }

  onMethod(event: Event): void {
    this.payMethod.set((event.target as HTMLSelectElement).value);
  }

  async confirmPay(): Promise<void> {
    const row = this.paying();
    if (!row || this.paySaving()) return;
    this.paySaving.set(true);
    try {
      const result = await this.workspace.pay(row.studentId, this.payAmount(), this.payMethod());
      this.paying.set(null);
      this.toast.show(
        result.remaining > 0
          ? `اتسجلت دفعة ${money(this.payAmount())} لـ ${row.student} · الباقي ${money(result.remaining)}`
          : `اتسجلت دفعة ${money(this.payAmount())} لـ ${row.student} · الاشتراك اكتمل`,
      );
      this.load();
    } catch (err) {
      this.toast.show(this.message(err, 'مش قادر أسجل الدفعة'));
    } finally {
      this.paySaving.set(false);
    }
  }

  statusClass(row: SubscriptionRow): string {
    if (row.status === 'مدفوع') {
      return 'ok';
    }
    return row.status === 'متأخر جزئياً' ? 'warn' : 'bad';
  }

  private message(err: unknown, fallback: string): string {
    const body = (err as { error?: { message?: string } })?.error;
    return body?.message ?? fallback;
  }
}
