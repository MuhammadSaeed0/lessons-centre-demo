import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { WorkspaceService } from '../core/workspace.service';
import { PagerComponent } from '../core/pager.component';
import { pageSlice, readPage } from '../core/paging';
import { Group, SessionTeacher, StudentListItem } from '../core/models';
import { groupName, money, num } from '../core/format';
import { ToastService } from '../core/toast.service';

interface GroupEditor {
  id: number;
  name: string;
  subject: string;
  grade: string;
  teacherId: number;
  fee: number;
  days: string;
  time: string;
  room: string;
  active: boolean;
  /** الزائر كتب الاسم بإيده، فمش بنغيّره لوحده لو غيّر المادة أو الصف أو المدرس بعدها. */
  nameTouched: boolean;
}

@Component({
  selector: 'app-groups',
  standalone: true,
  imports: [PagerComponent],
  templateUrl: './groups.page.html',
})
export class GroupsPage implements OnInit {
  private readonly workspace = inject(WorkspaceService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly groups = signal<Group[]>([]);
  readonly loading = signal(true);
  readonly editor = signal<GroupEditor | null>(null);
  readonly removing = signal<Group | null>(null);
  readonly roster = signal<Group | null>(null);
  readonly rosterPick = signal<number>(0);
  readonly saving = signal(false);
  readonly error = signal('');

  // تصفح القوايم الطويلة
  readonly groupPage = signal(1);

  readonly money = money;
  readonly num = num;

  readonly canEdit = computed(() => this.workspace.canEdit('groups'));
  /** المدرسين هنا للاختيار في المجموعة بس؛ إدارتهم في صفحة المدرسين. */
  readonly teachers = computed<SessionTeacher[]>(() => this.workspace.session()?.teachers ?? []);
  readonly grades = computed(() => this.workspace.session()?.grades ?? []);
  readonly subjects = computed(() => this.workspace.session()?.subjects ?? []);
  readonly pagedGroups = computed(() => pageSlice(this.groups(), this.groupPage()));

  readonly studentsTotal = computed(() => this.groups().reduce((sum, g) => sum + g.studentCount, 0));
  readonly teacherCount = computed(() => new Set(this.groups().map((g) => g.teacher)).size);
  readonly feesTotal = computed(() => this.groups().reduce((sum, g) => sum + g.monthlyFee * g.studentCount, 0));

  /** الطلبة اللي لسه مش في المجموعة المفتوحة، ومن صف المجموعة بس. */
  readonly candidates = computed(() => {
    const group = this.roster();
    const all: StudentListItem[] = this.workspace.session()?.students ?? [];
    if (!group) return [];
    const inside = new Set((group.students ?? []).map((s) => s.id));
    const grade = (group.grade ?? '').trim();
    return all.filter((s) => !inside.has(s.id) && (s.grade ?? '').trim() === grade);
  });

  ngOnInit(): void {
    this.route.queryParamMap.subscribe((params) => this.groupPage.set(readPage(params.get('gp'))));
    void this.workspace.ready().then(() => this.load());
  }

  setGroupPage(page: number): void {
    this.groupPage.set(page);
    this.syncParams();
  }

  private syncParams(): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { gp: this.groupPage() > 1 ? this.groupPage() : null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  load(): void {
    this.workspace.groups().subscribe({
      next: (groups) => {
        this.groups.set(groups);
        const open = this.roster();
        if (open) this.roster.set(groups.find((g) => g.id === open.id) ?? null);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  private teacherName(id: number): string {
    return this.teachers().find((teacher) => teacher.id === id)?.name ?? '';
  }

  // ===== المجموعات =====
  openNew(): void {
    this.error.set('');
    const subject = this.subjects()[0] ?? '';
    const grade = this.grades()[0] ?? '';
    const teacherId = this.teachers()[0]?.id ?? 0;
    this.editor.set({
      id: 0, name: groupName(subject, grade, this.teacherName(teacherId)), subject, grade, teacherId,
      fee: 0, days: '', time: '', room: '', active: true, nameTouched: false,
    });
  }

  openEdit(group: Group): void {
    this.error.set('');
    const teacher = this.teachers().find((t) => t.name === group.teacher);
    this.editor.set({
      id: group.id, name: group.name, subject: group.subject, grade: group.grade,
      // مجموعة من غير مدرس بتفضل كده لما تتفتح للتعديل، مش بتاخد أول مدرس في القايمة.
      teacherId: teacher?.id ?? 0, fee: group.monthlyFee,
      days: group.days, time: group.time, room: group.room ?? '', active: group.isActive,
      // المجموعة المحفوظة اسمها ثابت: تعديل المدرس أو المادة بعد كده مش بيعيد تسميتها.
      nameTouched: true,
    });
  }

  closeEditor(): void {
    this.editor.set(null);
  }

  patch<K extends keyof GroupEditor>(key: K, value: GroupEditor[K]): void {
    this.editor.update((draft) => {
      if (!draft) return draft;
      const next = { ...draft, [key]: value };
      if (key === 'name') next.nameTouched = true;
      if ((key === 'subject' || key === 'grade' || key === 'teacherId') && !next.nameTouched) {
        next.name = groupName(next.subject, next.grade, this.teacherName(next.teacherId));
      }
      return next;
    });
  }

  /** يرجّع الاسم المقترح لو الزائر عدّل الاسم بنفسه وبعدين عايز يرجع للتسمية التلقائية. */
  suggestName(): void {
    this.editor.update((draft) =>
      draft ? { ...draft, name: groupName(draft.subject, draft.grade, this.teacherName(draft.teacherId)), nameTouched: false } : draft,
    );
  }

  async save(): Promise<void> {
    const draft = this.editor();
    if (!draft || this.saving()) return;
    this.saving.set(true);
    this.error.set('');
    try {
      await this.workspace.saveGroup(draft);
      this.toast.show(draft.id ? 'اتحفظت المجموعة' : `اتضافت المجموعة ${draft.name}`);
      this.editor.set(null);
      this.load();
    } catch (err) {
      this.error.set(this.message(err, 'مش قادر أحفظ المجموعة'));
    } finally {
      this.saving.set(false);
    }
  }

  askRemove(group: Group): void {
    this.removing.set(group);
  }

  async confirmRemove(): Promise<void> {
    const group = this.removing();
    if (!group || this.saving()) return;
    this.saving.set(true);
    try {
      await this.workspace.remove('groups', group.id);
      this.toast.show(`اتمسحت المجموعة ${group.name}`);
      this.removing.set(null);
      this.load();
    } catch (err) {
      this.toast.show(this.message(err, 'مش قادر أمسح المجموعة'));
    } finally {
      this.saving.set(false);
    }
  }

  // ===== الطلبة في المجموعة =====
  openRoster(group: Group): void {
    this.rosterPick.set(0);
    this.roster.set(group);
  }

  closeRoster(): void {
    this.roster.set(null);
  }

  async addToRoster(): Promise<void> {
    const group = this.roster();
    const studentId = this.rosterPick();
    if (!group || !studentId || this.saving()) return;
    this.saving.set(true);
    try {
      await this.workspace.enroll(studentId, group.id);
      this.toast.show('اتسجل الطالب في المجموعة');
      this.rosterPick.set(0);
      this.load();
    } catch (err) {
      this.toast.show(this.message(err, 'مش قادر أسجل الطالب'));
    } finally {
      this.saving.set(false);
    }
  }

  async removeFromRoster(studentId: number): Promise<void> {
    const group = this.roster();
    if (!group || this.saving()) return;
    this.saving.set(true);
    try {
      await this.workspace.enroll(studentId, group.id, true);
      this.toast.show('اتشال الطالب من المجموعة');
      this.load();
    } catch (err) {
      this.toast.show(this.message(err, 'مش قادر أشيل الطالب'));
    } finally {
      this.saving.set(false);
    }
  }

  private message(err: unknown, fallback: string): string {
    const body = (err as { error?: { message?: string } })?.error;
    // status 0 = الشبكة قطعت أو السيرفر لسه صاحي من النوم: من غير رسالة خام من المتصفح
    const status = (err as { status?: number } | null)?.status ?? 0;
    if (status === 0) return fallback;
    return body?.message ?? fallback;
  }
}
