import { Component, computed, inject, signal } from '@angular/core';
import { WorkspaceService } from '../core/workspace.service';
import { ToastService } from '../core/toast.service';
import { num } from '../core/format';

type CatalogueKind = 'grade' | 'subject';

interface CatalogueRow {
  kind: CatalogueKind;
  name: string;
}

@Component({
  selector: 'app-catalogue',
  standalone: true,
  templateUrl: './catalogue.page.html',
})
export class CataloguePage {
  private readonly workspace = inject(WorkspaceService);
  private readonly toast = inject(ToastService);

  readonly num = num;

  readonly grades = computed(() => this.workspace.session()?.grades ?? []);
  readonly subjects = computed(() => this.workspace.session()?.subjects ?? []);
  readonly students = computed(() => this.workspace.session()?.students ?? []);
  readonly groups = computed(() => this.workspace.session()?.groups ?? []);
  readonly canEdit = computed(() => this.workspace.canEdit('groups'));

  readonly newGrade = signal('');
  readonly newSubject = signal('');
  readonly busy = signal(false);
  readonly error = signal('');

  readonly editing = signal<CatalogueRow | null>(null);
  readonly editValue = signal('');
  readonly removing = signal<CatalogueRow | null>(null);
  readonly removeError = signal('');

  add(kind: CatalogueKind): void {
    const value = (kind === 'grade' ? this.newGrade() : this.newSubject()).trim();
    if (!value || this.busy()) return;
    void this.run(async () => {
      await this.workspace.addCatalogue(kind, value);
      if (kind === 'grade') this.newGrade.set('');
      else this.newSubject.set('');
      this.toast.show(kind === 'grade' ? `اتضاف الصف ${value}` : `اتضافت المادة ${value}`);
    }, kind === 'grade' ? 'مش قادر أضيف الصف' : 'مش قادر أضيف المادة');
  }

  startEdit(kind: CatalogueKind, name: string): void {
    this.error.set('');
    this.editing.set({ kind, name });
    this.editValue.set(name);
  }

  cancelEdit(): void {
    this.editing.set(null);
    this.editValue.set('');
  }

  saveEdit(): void {
    const row = this.editing();
    const value = this.editValue().trim();
    if (!row || !value || this.busy()) return;
    void this.run(async () => {
      await this.workspace.renameCatalogue(row.kind, row.name, value);
      this.toast.show(row.kind === 'grade' ? `اتغيّر اسم الصف لـ ${value}` : `اتغيّر اسم المادة لـ ${value}`);
      this.cancelEdit();
    }, row.kind === 'grade' ? 'مش قادر أعدّل الصف' : 'مش قادر أعدّل المادة');
  }

  askRemove(kind: CatalogueKind, name: string): void {
    this.error.set('');
    this.removeError.set('');
    this.removing.set({ kind, name });
  }

  closeRemove(): void {
    this.removing.set(null);
    this.removeError.set('');
  }

  confirmRemove(): void {
    const row = this.removing();
    if (!row || this.busy()) return;
    this.busy.set(true);
    this.removeError.set('');
    this.workspace
      .removeCatalogue(row.kind, row.name)
      .then(() => {
        this.toast.show(row.kind === 'grade' ? `اتمسح الصف ${row.name}` : `اتمسحت المادة ${row.name}`);
        this.closeRemove();
      })
      .catch((err) => {
        // السبب (عدد الطلبة والمجموعات) بيتعرض جوه النافذة نفسها.
        this.removeError.set(this.message(err, 'مش قادر أمسح اللي اختارته'));
      })
      .finally(() => this.busy.set(false));
  }

  /** عدد اللي بيستخدم الصف أو المادة، عشان يبان ليه المسح بيتوقف. */
  usage(kind: CatalogueKind, name: string): string {
    const same = (value: string | undefined) => (value ?? '').trim() === name.trim();
    if (kind === 'grade') {
      const students = this.students().filter((s) => same(s.grade)).length;
      const groups = this.groups().filter((g) => same(g.grade)).length;
      if (students === 0 && groups === 0) return 'مفيش طلبة أو مجموعات عليه';
      return `${students} طالب · ${groups} مجموعة`;
    }
    const groups = this.groups().filter((g) => same(g.subject)).length;
    if (groups === 0) return 'مفيش مجموعات عليها';
    return `${groups} مجموعة`;
  }

  private async run(work: () => Promise<void>, fallback: string): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      await work();
    } catch (err) {
      this.error.set(this.message(err, fallback));
    } finally {
      this.busy.set(false);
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
