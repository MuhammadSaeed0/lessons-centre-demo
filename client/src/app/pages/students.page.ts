import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { WorkspaceService } from '../core/workspace.service';
import { PagerComponent } from '../core/pager.component';
import { pageSlice, readPage } from '../core/paging';
import { Group, StudentDetail, StudentListItem } from '../core/models';
import { money, num } from '../core/format';
import { ToastService } from '../core/toast.service';

interface Editor {
  id: number;
  name: string;
  grade: string;
  guardianName: string;
  guardianPhone: string;
  phone: string;
  active: boolean;
}

const EMPTY: Editor = { id: 0, name: '', grade: '', guardianName: '', guardianPhone: '', phone: '', active: true };

interface Renewal {
  studentId: number;
  name: string;
  current: string;
  grade: string;
  date: string;
}

interface Graduation {
  studentId: number;
  name: string;
  grade: string;
  date: string;
}

@Component({
  selector: 'app-students',
  standalone: true,
  imports: [PagerComponent],
  templateUrl: './students.page.html',
})
export class StudentsPage implements OnInit {
  private readonly workspace = inject(WorkspaceService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly students = signal<StudentListItem[]>([]);
  readonly groups = signal<Group[]>([]);
  readonly loading = signal(true);
  readonly search = signal('');
  readonly groupFilter = signal<number | null>(null);
  readonly page = signal(1);

  readonly selected = signal<StudentDetail | null>(null);
  readonly detailLoading = signal(false);

  readonly editor = signal<Editor | null>(null);
  readonly renewal = signal<Renewal | null>(null);
  readonly graduation = signal<Graduation | null>(null);
  readonly removing = signal<StudentListItem | null>(null);
  readonly saving = signal(false);
  readonly error = signal('');

  readonly money = money;
  readonly num = num;

  readonly canEdit = computed(() => this.workspace.canEdit('students'));
  readonly grades = computed(() => this.workspace.session()?.grades ?? []);
  readonly ladder = computed(() => this.workspace.session()?.gradeLadder ?? []);

  readonly filtered = computed(() => {
    const term = this.search().trim();
    const groupId = this.groupFilter();
    return this.students().filter((s) => {
      const matchesTerm =
        !term ||
        s.name.includes(term) ||
        s.guardianName.includes(term) ||
        s.guardianPhone.includes(term);
      const matchesGroup = !groupId || this.groupsOf(s).includes(groupId);
      return matchesTerm && matchesGroup;
    });
  });

  /** الصفحة اللي بتتعرض دلوقتي من القايمة المفلترة. */
  readonly paged = computed(() => pageSlice(this.filtered(), this.page()));

  readonly lateCount = computed(() => this.students().filter((s) => s.unpaidMonths > 0).length);
  readonly monthlyTotal = computed(() => this.students().reduce((sum, s) => sum + s.monthlyTotal, 0));

  ngOnInit(): void {
    // الصفحة والفلتر في الرابط، عشان يفضلوا زي ما هما مع الريفريش والرجوع.
    this.route.queryParamMap.subscribe((params) => {
      this.search.set(params.get('q') ?? '');
      const group = Number.parseInt(params.get('group') ?? '', 10);
      this.groupFilter.set(Number.isFinite(group) && group > 0 ? group : null);
      this.page.set(readPage(params.get('page')));
    });
    void this.workspace.ready().then(() => this.load());
  }

  load(): void {
    this.workspace.students().subscribe({
      next: (rows) => {
        this.students.set(rows);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
    this.workspace.groups().subscribe((groups) => this.groups.set(groups));
  }

  groupsOf(student: StudentListItem): number[] {
    return this.groups()
      .filter((g) => student.groups.includes(g.name))
      .map((g) => g.id);
  }

  onSearch(event: Event): void {
    this.search.set((event.target as HTMLInputElement).value);
    this.page.set(1);
    this.syncParams();
  }

  setGroup(id: number | null): void {
    this.groupFilter.set(id);
    this.page.set(1);
    this.syncParams();
  }

  setPage(page: number): void {
    this.page.set(page);
    this.syncParams();
  }

  private syncParams(): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        q: this.search().trim() || null,
        group: this.groupFilter() ?? null,
        page: this.page() > 1 ? this.page() : null,
      },
      replaceUrl: true,
    });
  }

  openStudent(id: number): void {
    this.detailLoading.set(true);
    this.workspace.student(id).subscribe({
      next: (detail) => {
        this.selected.set(detail);
        this.detailLoading.set(false);
      },
      error: () => this.detailLoading.set(false),
    });
  }

  closeStudent(): void {
    this.selected.set(null);
  }

  // ===== إضافة وتعديل =====
  openNew(): void {
    this.error.set('');
    this.editor.set({ ...EMPTY });
  }

  openEdit(student: StudentListItem): void {
    this.error.set('');
    this.editor.set({
      id: student.id,
      name: student.name,
      grade: student.grade,
      guardianName: student.guardianName,
      guardianPhone: student.guardianPhone,
      phone: student.phone ?? '',
      active: student.isActive,
    });
  }

  closeEditor(): void {
    this.editor.set(null);
  }

  // ===== تجديد العام الدراسي =====
  /** الصف اللي بعده في ترتيب السنتر، وفاضي لو الطالب في آخر صف. */
  nextGrade(current: string): string {
    const ladder = this.ladder();
    const index = ladder.indexOf(current);
    return index >= 0 && index + 1 < ladder.length ? ladder[index + 1] : '';
  }

  /** التجديد متاح لأي طالب في السنتر: الصف اللي بعده، أو نفس الصف لو بيعيد السنة (آخر صف). */
  canRenew(current: string): boolean {
    return this.canEdit() && this.ladder().length > 0 && this.ladder().includes(current);
  }

  /** آخر صف في السنتر: مفيش صف بعده، فالمتاح تخرج يدوي بدل الترقية. */
  isFinalGrade(current: string): boolean {
    const ladder = this.ladder();
    return ladder.length > 0 && ladder[ladder.length - 1] === current;
  }

  canGraduate(current: string): boolean {
    return this.canEdit() && this.isFinalGrade(current);
  }

  graduatedOf(studentId: number): boolean {
    return (this.students().find((s) => s.id === studentId) as StudentListItem & { graduated?: boolean } | undefined)?.graduated === true;
  }

  openGraduation(student: { id: number; name: string; grade: string }): void {
    this.error.set('');
    const today = this.workspace.session()?.today ?? new Date().toISOString().slice(0, 10);
    const since = (this.students().find((s) => s.id === student.id) as
      | (StudentListItem & { gradeSince?: string })
      | undefined)?.gradeSince;
    // لو فترة الصف الحالي بادئة في المستقبل، الافتراضي يبقى بدايتها بدل تاريخ النهارده.
    this.graduation.set({
      studentId: student.id,
      name: student.name,
      grade: student.grade,
      date: since && since > today ? since : today,
    });
  }

  closeGraduation(): void {
    this.graduation.set(null);
  }

  patchGraduation<K extends keyof Graduation>(key: K, value: Graduation[K]): void {
    this.graduation.update((draft) => (draft ? { ...draft, [key]: value } : draft));
  }

  async saveGraduation(): Promise<void> {
    const draft = this.graduation();
    if (!draft || this.saving()) return;
    this.saving.set(true);
    this.error.set('');
    try {
      await this.workspace.graduate(draft.studentId, draft.date);
      this.toast.show(`اتسجل تخرج ${draft.name} · سجله كله محفوظ`);
      this.graduation.set(null);
      this.load();
      if (this.selected()) this.openStudent(this.selected()!.id);
    } catch (err) {
      this.error.set(this.message(err, 'مش قادر أسجل التخرج'));
    } finally {
      this.saving.set(false);
    }
  }

  /** أول سبتمبر اللي بعد بداية فترة الصف الحالي: بداية العام الدراسي الجديد. */
  private nextSchoolYearStart(studentId: number): string {
    const row = this.students().find((s) => s.id === studentId) as
      | (StudentListItem & { gradeSince?: string })
      | undefined;
    const today = this.workspace.session()?.today ?? new Date().toISOString().slice(0, 10);
    const start = row?.gradeSince ?? today;
    const year = Number(start.slice(0, 4));
    return `${(Number.isFinite(year) ? year : Number(today.slice(0, 4))) + 1}-09-01`;
  }

  openRenewal(student: { id: number; name: string; grade: string }): void {
    this.error.set('');
    this.renewal.set({
      studentId: student.id,
      name: student.name,
      current: student.grade,
      grade: this.nextGrade(student.grade) || student.grade,
      date: this.nextSchoolYearStart(student.id),
    });
  }

  closeRenewal(): void {
    this.renewal.set(null);
  }

  patchRenewal<K extends keyof Renewal>(key: K, value: Renewal[K]): void {
    this.renewal.update((draft) => (draft ? { ...draft, [key]: value } : draft));
  }

  historyOf(studentId: number): { grade: string; from: string; to?: string | null }[] {
    const row = this.students().find((s) => s.id === studentId) as
      | (StudentListItem & { gradeHistory?: { grade: string; from: string; to?: string | null }[] })
      | undefined;
    return row?.gradeHistory ?? [];
  }

  async saveRenewal(): Promise<void> {
    const draft = this.renewal();
    if (!draft || this.saving()) return;
    this.saving.set(true);
    this.error.set('');
    try {
      await this.workspace.renew(draft.studentId, draft.grade, draft.date);
      this.toast.show(draft.grade === draft.current ? `اتسجل ${draft.name} في نفس الصف للعام الجديد` : `اتنقل ${draft.name} إلى ${draft.grade}`);
      this.renewal.set(null);
      this.load();
      if (this.selected()) this.openStudent(this.selected()!.id);
    } catch (err) {
      this.error.set(this.message(err, 'مش قادر أسجل العام الجديد'));
    } finally {
      this.saving.set(false);
    }
  }

  patch(key: keyof Editor, value: string | boolean): void {
    this.editor.update((draft) => (draft ? { ...draft, [key]: value } : draft));
  }

  async save(): Promise<void> {
    const draft = this.editor();
    if (!draft || this.saving()) return;
    this.saving.set(true);
    this.error.set('');
    try {
      await this.workspace.saveStudent(draft);
      this.toast.show(draft.id ? 'اتحفظت بيانات الطالب' : `اتضاف الطالب ${draft.name}`);
      this.editor.set(null);
      this.load();
    } catch (err) {
      this.error.set(this.message(err, 'مش قادر أحفظ بيانات الطالب'));
    } finally {
      this.saving.set(false);
    }
  }

  askRemove(student: StudentListItem): void {
    this.removing.set(student);
  }

  closeRemove(): void {
    this.removing.set(null);
  }

  async confirmRemove(): Promise<void> {
    const student = this.removing();
    if (!student || this.saving()) return;
    this.saving.set(true);
    try {
      await this.workspace.remove('students', student.id);
      this.toast.show(`اتمسح الطالب ${student.name}`);
      this.removing.set(null);
      this.load();
    } catch (err) {
      this.toast.show(this.message(err, 'مش قادر أمسح الطالب'));
    } finally {
      this.saving.set(false);
    }
  }

  statusClass(student: StudentListItem): string {
    if (!student.isActive) {
      return 'neutral';
    }
    if (student.unpaidMonths >= 2) {
      return 'bad';
    }
    return student.unpaidMonths === 1 ? 'warn' : 'ok';
  }

  /** حالة دفع المجموعة دي في الشهر الحالي، لو الاشتراكات متولدة. */
  chargeOf(student: StudentListItem, group: string) {
    return student.charges?.find((charge) => charge.group === group) ?? null;
  }

  chargeClass(charge: { status: string }): string {
    return charge.status === 'paid' ? 'ok' : charge.status === 'partial' ? 'warn' : 'bad';
  }

  statusText(student: StudentListItem): string {
    if (!student.isActive) {
      return 'موقوف';
    }
    if (student.unpaidMonths >= 2) {
      return `متأخر ${student.unpaidMonths} شهور`;
    }
    return student.unpaidMonths === 1 ? 'متأخر شهر' : 'منتظم';
  }

  private message(err: unknown, fallback: string): string {
    const body = (err as { error?: { message?: string } })?.error;
    // status 0 = الشبكة قطعت أو السيرفر لسه صاحي من النوم: من غير رسالة خام من المتصفح
    const status = (err as { status?: number } | null)?.status ?? 0;
    if (status === 0) return fallback;
    return body?.message ?? fallback;
  }
}
