import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { WorkspaceService } from '../core/workspace.service';
import { PagerComponent } from '../core/pager.component';
import { pageSlice, readPage } from '../core/paging';
import { AttendanceRow, AttendanceStatus, Group } from '../core/models';
import { dayLabel, num, todayIso } from '../core/format';
import { ToastService } from '../core/toast.service';

@Component({
  selector: 'app-attendance',
  standalone: true,
  imports: [PagerComponent],
  templateUrl: './attendance.page.html',
})
export class AttendancePage implements OnInit {
  private readonly workspace = inject(WorkspaceService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly groups = signal<Group[]>([]);
  readonly groupId = signal<number | null>(null);
  readonly date = signal(todayIso());
  readonly recentDates = signal<string[]>([]);
  private request = 0;
  readonly rows = signal<AttendanceRow[]>([]);
  readonly page = signal(1);
  readonly loading = signal(true);
  readonly saving = signal(false);

  readonly num = num;
  readonly dayLabel = dayLabel;
  readonly canEdit = computed(() => this.workspace.canEdit('attendance'));

  readonly statuses: { value: AttendanceStatus; label: string; css: string }[] = [
    { value: 'Present', label: 'حاضر', css: 'present' },
    { value: 'Absent', label: 'غايب', css: 'absent' },
    { value: 'Late', label: 'متأخر', css: 'late' },
    { value: 'Excused', label: 'بإذن', css: 'excused' },
  ];

  readonly counts = computed(() => {
    const rows = this.rows();
    return {
      present: rows.filter((r) => r.status === 'Present').length,
      absent: rows.filter((r) => r.status === 'Absent').length,
      late: rows.filter((r) => r.status === 'Late').length,
      excused: rows.filter((r) => r.status === 'Excused').length,
      total: rows.length,
    };
  });

  /** كشف الحصة على صفحات، عشان المجموعات الكبيرة تفضل مقروءة. */
  readonly pagedRows = computed(() => pageSlice(this.rows(), this.page()));

  ngOnInit(): void {
    this.route.queryParamMap.subscribe((params) => this.page.set(readPage(params.get('page'))));
    void this.workspace.ready().then(() => this.loadGroups());
  }

  setPage(page: number): void {
    this.page.set(page);
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { page: page > 1 ? page : null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  private loadGroups(): void {
    this.workspace.groups().subscribe({
      next: (groups) => {
        this.groups.set(groups);
        if (groups.length > 0) {
          this.groupId.set(groups[0].id);
          this.load();
        } else {
          this.loading.set(false);
        }
      },
      error: () => this.loading.set(false),
    });
  }

  load(date?: string): void {
    const request = ++this.request;
    this.loading.set(true);
    this.workspace.attendance(this.groupId() ?? undefined, date).subscribe({
      next: (sheet) => {
        if (request !== this.request) return;
        this.groupId.set(sheet.groupId);
        this.date.set(sheet.date);
        this.recentDates.set(sheet.recentDates ?? []);
        this.rows.set(sheet.rows);
        this.loading.set(false);
      },
      error: () => {
        if (request === this.request) {
          this.rows.set([]);
          this.recentDates.set([]);
          this.loading.set(false);
        }
      },
    });
  }

  onGroupChange(event: Event): void {
    this.groupId.set(Number((event.target as HTMLSelectElement).value));
    this.load();
    this.page.set(1);
  }

  onDateChange(event: Event): void {
    this.date.set((event.target as HTMLInputElement).value);
    this.load(this.date());
    this.page.set(1);
  }

  setStatus(studentId: number, status: AttendanceStatus): void {
    this.rows.update((rows) => rows.map((r) => (r.studentId === studentId ? { ...r, status } : r)));
  }

  markAllPresent(): void {
    this.rows.update((rows) => rows.map((r) => ({ ...r, status: 'Present' as AttendanceStatus })));
  }

  async save(): Promise<void> {
    const groupId = this.groupId();
    if (!groupId || !this.canEdit() || this.saving()) return;
    this.saving.set(true);
    try {
      await this.workspace.saveAttendance(
        groupId,
        this.date(),
        this.rows().map((r) => ({ studentId: r.studentId, status: r.status ?? 'Present' })),
      );
      this.toast.show('اتحفظ الحضور');
      this.load(this.date());
    } catch (err) {
      const body = (err as { error?: { message?: string } })?.error;
      this.toast.show(body?.message ?? 'مش قادر أحفظ، جرّب تاني');
    } finally {
      this.saving.set(false);
    }
  }

  statusOf(row: AttendanceRow): string {
    return row.status ?? '';
  }
}
