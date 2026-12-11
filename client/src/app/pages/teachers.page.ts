import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { WorkspaceService } from '../core/workspace.service';
import { PagerComponent } from '../core/pager.component';
import { pageSlice, readPage } from '../core/paging';
import { SessionTeacher } from '../core/models';
import { num } from '../core/format';
import { ToastService } from '../core/toast.service';

interface TeacherEditor {
  id: number;
  name: string;
  phone: string;
  specialty: string;
  active: boolean;
}

@Component({
  selector: 'app-teachers',
  standalone: true,
  imports: [PagerComponent],
  templateUrl: './teachers.page.html',
})
export class TeachersPage implements OnInit {
  private readonly workspace = inject(WorkspaceService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly search = signal('');
  readonly page = signal(1);

  readonly editor = signal<TeacherEditor | null>(null);
  readonly removing = signal<SessionTeacher | null>(null);
  readonly removeMode = signal<'delete-groups' | 'keep-groups' | null>(null);
  readonly removeError = signal('');
  readonly saving = signal(false);
  readonly error = signal('');

  readonly num = num;

  readonly canEdit = computed(() => this.workspace.canEdit('teachers'));
  readonly teachers = computed<SessionTeacher[]>(() => this.workspace.session()?.teachers ?? []);

  /** فلتر واحد بيدور في الاسم والتخصص والتليفون، والتصفح بيمشي على النتيجة. */
  readonly rows = computed(() => {
    const term = this.search().trim();
    const all = this.teachers();
    if (!term) return all;
    return all.filter(
      (teacher) =>
        teacher.name.includes(term) || (teacher.specialty ?? '').includes(term) || (teacher.phone ?? '').includes(term),
    );
  });

  readonly paged = computed(() => pageSlice(this.rows(), this.page()));

  readonly groupsTotal = computed(() => this.teachers().reduce((sum, teacher) => sum + teacher.groupCount, 0));
  readonly studentsTotal = computed(() => this.teachers().reduce((sum, teacher) => sum + teacher.studentCount, 0));

  /** مجموعات المدرس اللي بنمسحه، عشان تبان بالاسم في نافذة المسح. */
  readonly removingGroups = computed(() => this.removing()?.groups ?? []);

  ngOnInit(): void {
    this.route.queryParamMap.subscribe((params) => this.page.set(readPage(params.get('page'))));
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

  onSearch(event: Event): void {
    this.search.set((event.target as HTMLInputElement).value);
    // الفلتر بيرجّعك لأول صفحة، عشان ما تفضلش على صفحة فاضية.
    this.setPage(1);
  }

  // ===== إضافة وتعديل =====
  openNew(): void {
    this.error.set('');
    this.editor.set({ id: 0, name: '', phone: '', specialty: '', active: true });
  }

  openEdit(teacher: SessionTeacher): void {
    this.error.set('');
    this.editor.set({
      id: teacher.id, name: teacher.name, phone: teacher.phone, specialty: teacher.specialty, active: teacher.isActive,
    });
  }

  closeEditor(): void {
    this.editor.set(null);
  }

  patch<K extends keyof TeacherEditor>(key: K, value: TeacherEditor[K]): void {
    this.editor.update((draft) => (draft ? { ...draft, [key]: value } : draft));
  }

  async save(): Promise<void> {
    const draft = this.editor();
    if (!draft || this.saving()) return;
    this.saving.set(true);
    this.error.set('');
    try {
      await this.workspace.saveTeacher(draft);
      this.toast.show(draft.id ? 'اتحفظت بيانات المدرس' : `اتضاف المدرس ${draft.name}`);
      this.editor.set(null);
    } catch (err) {
      this.error.set(this.message(err, 'مش قادر أحفظ المدرس'));
    } finally {
      this.saving.set(false);
    }
  }

  // ===== مسح =====
  askRemove(teacher: SessionTeacher): void {
    this.removeError.set('');
    this.removeMode.set(null);
    this.removing.set(teacher);
  }

  closeRemove(): void {
    this.removing.set(null);
    this.removeMode.set(null);
    this.removeError.set('');
  }

  async confirmRemove(): Promise<void> {
    const teacher = this.removing();
    if (!teacher || this.saving()) return;
    this.saving.set(true);
    this.removeError.set('');
    try {
      await this.workspace.remove('teachers', teacher.id, 0, this.removeMode() ?? undefined);
      this.toast.show(`اتمسح المدرس ${teacher.name}`);
      this.closeRemove();
    } catch (err) {
      this.removeError.set(this.message(err, 'مش قادر أمسح المدرس'));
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
