import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { ApiService } from './api.service';
import {
  AttendanceSheet,
  AttendanceStatus,
  BillingMonth,
  Group,
  MonthlyReport,
  SessionInfo,
  StudentDetail,
  StudentListItem,
} from './models';

export type Mode = 'sample' | 'practice';
export type Role = 'Manager' | 'Reception' | 'Guardian';

/**
 * مصدر واحد للبيانات: لو الزائر بدأ جلسة تجربة، كل الشاشات بتقرأ من نسخته الخاصة
 * وتعدّل فيها. لو مفيش جلسة، الشاشات بتقرأ نموذج العرض المشترك للقراءة فقط.
 */
@Injectable({ providedIn: 'root' })
export class WorkspaceService {
  private readonly http = inject(HttpClient);
  private readonly api = inject(ApiService);

  private readonly modeState = signal<Mode>('sample');
  private readonly sessionState = signal<SessionInfo | null>(null);
  private readonly readyState = signal(false);

  readonly mode = this.modeState.asReadonly();
  readonly session = this.sessionState.asReadonly();
  readonly readyState$ = this.readyState.asReadonly();
  readonly isPractice = computed(() => this.modeState() === 'practice');
  readonly role = computed(() => this.sessionState()?.role ?? null);
  readonly can = computed(() => this.sessionState()?.can ?? {});
  readonly flags = computed(() => this.sessionState()?.flags ?? []);
  readonly activity = computed(() => this.sessionState()?.activity ?? []);

  private initPromise: Promise<void> | null = null;

  /** الشاشات بتستنى ده قبل ما تحمّل، عشان تعرف تقرأ من الجلسة ولا من النموذج. */
  ready(): Promise<void> {
    if (!this.initPromise) this.initPromise = this.detect();
    return this.initPromise;
  }

  canEdit(area: keyof NonNullable<SessionInfo['can']>): boolean {
    return this.isPractice() && this.can()[area] === true;
  }

  private async detect(): Promise<void> {
    try {
      const session = await firstValueFrom(this.http.get<SessionInfo>('/api/practice/state'));
      this.sessionState.set(session);
      this.modeState.set('practice');
    } catch {
      this.sessionState.set(null);
      this.modeState.set('sample');
    } finally {
      this.readyState.set(true);
    }
  }

  async start(role: Role = 'Manager'): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/start', { role }));
    this.initPromise = this.detect();
    await this.initPromise;
  }

  async leave(): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/leave', {}));
    this.sessionState.set(null);
    this.modeState.set('sample');
  }

  async refresh(): Promise<void> {
    await this.detect();
  }

  // ===== قراءة =====
  students(): Observable<StudentListItem[]> {
    if (!this.isPractice()) return this.api.students();
    return this.http.get<SessionInfo>('/api/practice/state').pipe(map((s) => s.students));
  }

  groups(): Observable<Group[]> {
    if (!this.isPractice()) return this.api.groups();
    return this.http.get<SessionInfo>('/api/practice/state').pipe(map((s) => s.groups));
  }

  student(id: number): Observable<StudentDetail> {
    return this.isPractice() ? this.http.get<StudentDetail>(`/api/practice/student/${id}`) : this.api.student(id);
  }

  attendance(groupId?: number, date?: string): Observable<AttendanceSheet> {
    if (!this.isPractice()) return this.api.attendance(groupId, date);
    const params: string[] = [];
    if (groupId) params.push(`groupId=${groupId}`);
    if (date) params.push(`date=${date}`);
    return this.http.get<AttendanceSheet>(`/api/practice/attendance${params.length ? '?' + params.join('&') : ''}`);
  }

  billing(month: string): Observable<BillingMonth> {
    return this.isPractice() ? this.http.get<BillingMonth>(`/api/practice/billing?month=${month}`) : this.api.billing(month);
  }

  report(month: string): Observable<MonthlyReport> {
    return this.isPractice()
      ? this.http.get<MonthlyReport>(`/api/practice/report?month=${month}`)
      : this.api.monthlyReport(month);
  }

  // ===== تعديل (جلسة التجربة فقط) =====
  async saveStudent(body: {
    id: number; name: string; grade: string; guardianName: string; guardianPhone: string; phone: string; active: boolean;
  }): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/student', body));
    await this.refresh();
  }

  async saveTeacher(body: { id: number; name: string; phone: string; specialty: string; active: boolean }): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/teacher', body));
    await this.refresh();
  }

  async saveGroup(body: {
    id: number; name: string; subject: string; grade: string; teacherId: number;
    fee: number; days: string; time: string; room: string; active: boolean;
  }): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/group', body));
    await this.refresh();
  }

  /** تجديد العام الدراسي لطالب واحد: صف جديد (أو نفس الصف لو بيعيد) من تاريخ محدد. */
  async renew(studentId: number, grade: string, date: string): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/renewal', { studentId, grade, date }));
    await this.refresh();
  }

  /** تخرج يدوي لطالب في آخر صف: بيقفل فترته الحالية وبيحفظ السجل كله. */
  async graduate(studentId: number, date: string): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/graduate', { studentId, date }));
    await this.refresh();
  }

  async enroll(studentId: number, groupId: number, remove = false): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/enroll', { studentId, groupId, remove }));
    await this.refresh();
  }

  /** الدفعة بتتسجل على مجموعة معيّنة، مش على الطالب ككل. */
  async pay(
    studentId: number,
    groupId: number,
    amount: number,
    method: string,
    note = '',
  ): Promise<{ paid: number; remaining: number; status: string; groupId?: number; group?: string }> {
    const result = await firstValueFrom(
      this.http.post<{ paid: number; remaining: number; status: string; groupId?: number; group?: string }>('/api/practice/payment', {
        studentId,
        groupId,
        amount,
        method,
        note,
      }),
    );
    await this.refresh();
    return result;
  }

  async generate(month: string): Promise<number> {
    const result = await firstValueFrom(this.http.post<{ created: number }>('/api/practice/generate', { month }));
    await this.refresh();
    return result.created;
  }

  async saveAttendance(groupId: number, date: string, rows: { studentId: number; status: AttendanceStatus }[]): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/attendance', { groupId, date, rows }));
    await this.refresh();
  }

  async remove(
    area: 'students' | 'groups' | 'teachers' | 'branches' | 'exams' | 'whatsapp',
    id: number,
    reassignTo = 0,
    mode?: 'delete-groups' | 'keep-groups' | 'reassign',
  ): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/delete', { area, id, reassignTo: reassignTo || null, mode: mode ?? null }));
    await this.refresh();
  }

  /** صف أو مادة جديدة في السنتر، بتظهر على طول في قوايم إضافة مجموعة. */
  async addCatalogue(kind: 'grade' | 'subject', name: string): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/catalogue', { kind, name }));
    await this.refresh();
  }

  async renameCatalogue(kind: 'grade' | 'subject', from: string, to: string): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/catalogue/rename', { kind, from, name: to }));
    await this.refresh();
  }

  async removeCatalogue(kind: 'grade' | 'subject', name: string): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/catalogue/delete', { kind, name }));
    await this.refresh();
  }

  async saveDraft(id: number, to: string, text: string): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/draft', { id, to, text }));
    await this.refresh();
  }

  async saveSimple(area: 'branches' | 'exams', id: number, name: string, detail: string): Promise<void> {
    await firstValueFrom(this.http.post(`/api/practice/simple/${area}`, { id, name, detail }));
    await this.refresh();
  }

  /** الاسم والصفحات والألوان والخط والخصائص بتتطبق على نفس الجلسة، فالتعديلات اللي اتعملت بتفضل موجودة. */
  async applyPreferences(prefs: {
    centreName: string;
    pages: string[];
    flags: string[];
    primaryColor: string;
    buttonColor: string;
    font: string;
  }): Promise<void> {
    await firstValueFrom(
      this.http.post('/api/practice/preferences', {
        centreName: prefs.centreName,
        pages: prefs.pages,
        primaryColor: prefs.primaryColor,
        buttonColor: prefs.buttonColor,
        font: prefs.font,
      }),
    );
    const current = new Set(this.sessionState()?.flags ?? []);
    for (const key of new Set([...current, ...prefs.flags])) {
      const on = prefs.flags.includes(key);
      if (current.has(key) !== on) {
        await firstValueFrom(this.http.post('/api/practice/flag', { key, on }));
      }
    }
    await this.refresh();
  }

  async toggleFlag(key: string, on: boolean): Promise<void> {
    await firstValueFrom(this.http.post('/api/practice/flag', { key, on }));
    await this.refresh();
  }
}
