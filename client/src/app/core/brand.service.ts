import { Injectable, computed, inject, signal } from '@angular/core';
import { ApiService } from './api.service';
import { Centre } from './models';

/**
 * اسم السنتر اللي بيظهر في كل الشاشات.
 * ده اللي بيخلي محمد يعرض الديمو باسم السنتر اللي قدامه في ثانية.
 */
@Injectable({ providedIn: 'root' })
export class BrandService {
  private readonly api = inject(ApiService);
  private readonly state = signal<Centre | null>(null);
  private readonly loadingState = signal(true);
  private readonly errorState = signal<string | null>(null);

  readonly centre = computed(() => this.state());
  readonly loading = computed(() => this.loadingState());
  readonly error = computed(() => this.errorState());
  private readonly nameOverride = signal(this.readName());
  readonly canWrite = signal(false);
  readonly whatsappUrl = signal<string | null>(null);
  readonly name = computed(() => this.nameOverride() || this.state()?.name || 'سنتر النخبة');

  load(): void {
    this.loadingState.set(true);
    this.api.options().subscribe({next: (options) => {
      this.canWrite.set(options.canWrite);
      this.whatsappUrl.set(options.whatsappUrl);
    }, error: () => this.canWrite.set(false)});
    this.api.centre().subscribe({
      next: (centre) => {
        this.apply(centre);
        this.loadingState.set(false);
      },
      error: () => {
        this.errorState.set('مش قادر أوصل للسيرفر. اتأكد إن الـ API شغال.');
        this.loadingState.set(false);
      },
    });
  }

  /** اسم السنتر اللي الزائر اختاره في جلسة التجربة. */
  setPreviewName(value: string): void {
    const clean = (value ?? '').trim();
    if (!clean) return;
    this.nameOverride.set(clean);
    try { sessionStorage.setItem('lesson-centre-preview-name', clean); } catch { /* tab memory still works */ }
    this.updateTitle();
  }

  /** رجّع اسم العرض المشترك بعد ما الجلسة تقفل. */
  clearPreviewName(): void {
    this.nameOverride.set('');
    try { sessionStorage.removeItem('lesson-centre-preview-name'); } catch { /* ignore */ }
    this.updateTitle();
  }

  async rename(value: string): Promise<{name: string}> {
    const clean = value.trim();
    const name = clean.startsWith('سنتر ') ? clean : `سنتر ${clean}`;
    this.nameOverride.set(name);
    try { sessionStorage.setItem('lesson-centre-preview-name', name); } catch { /* tab memory still works */ }
    this.updateTitle();
    return { name };
  }

  private readName(): string {
    try { return sessionStorage.getItem('lesson-centre-preview-name') || ''; } catch { return ''; }
  }

  updateTitle(): void { document.title = `${this.name()} | نظام إدارة السنتر`; }

  private apply(centre: Centre): void {
    this.state.set(centre);
    this.errorState.set(null);
    if (location.pathname !== '/') this.updateTitle();
  }
}
