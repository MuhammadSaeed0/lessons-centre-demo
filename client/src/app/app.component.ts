import { Component, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { BrandService } from './core/brand.service';
import { normalizeHex, PALETTES, Palette, ThemeService } from './core/theme.service';
import { ToastService } from './core/toast.service';
import { WorkspaceService } from './core/workspace.service';
import { dayLabel, todayIso } from './core/format';

interface NavItem {
  path: string;
  label: string;
  icon: string;
}

interface Option {
  key: string;
  label: string;
}

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.component.html',
})
export class AppComponent {
  private readonly router = inject(Router);
  readonly brand = inject(BrandService);
  readonly toast = inject(ToastService);
  readonly workspace = inject(WorkspaceService);
  readonly theme = inject(ThemeService);

  readonly nav: NavItem[] = [
    {
      path: 'students',
      label: 'الطلاب',
      icon: 'M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2M9 7a4 4 0 1 0 0 8 4 4 0 0 0 0-8M22 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75',
    },
    {
      path: 'groups',
      label: 'المجموعات',
      icon: 'M12 2 2 7l10 5 10-5-10-5zM2 17l10 5 10-5M2 12l10 5 10-5',
    },
    {
      path: 'teachers',
      label: 'المدرسين',
      icon: 'M12 14a4 4 0 1 0 0-8 4 4 0 0 0 0 8M4 21v-1a5 5 0 0 1 5-5h6a5 5 0 0 1 5 5v1',
    },
    {
      path: 'catalogue',
      label: 'الصفوف والمواد',
      icon: 'M4 6h16M4 12h16M4 18h10M18 15l3 3-3 3',
    },
    {
      path: 'attendance',
      label: 'الحضور',
      icon: 'M9 11l3 3L22 4M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11',
    },
    {
      path: 'billing',
      label: 'الاشتراكات',
      icon: 'M2 7h20v12a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V7zM2 7l2-4h16l2 4M2 12h20',
    },
    {
      path: 'report',
      label: 'تقرير الشهر',
      icon: 'M3 3v18h18M8 17V9M13 17V5M18 17v-6',
    },
  ];

  readonly pageOptions: Option[] = [
    { key: 'students', label: 'الطلاب' },
    { key: 'groups', label: 'المجموعات' },
    { key: 'teachers', label: 'المدرسين' },
    { key: 'catalogue', label: 'الصفوف والمواد' },
    { key: 'attendance', label: 'الحضور' },
    { key: 'billing', label: 'الاشتراكات والمدفوعات' },
    { key: 'report', label: 'تقرير الشهر' },
  ];

  readonly flagOptions: Option[] = [
    { key: 'payments', label: 'تسجيل الدفعات' },
    { key: 'teachers', label: 'حسابات المدرسين' },
    { key: 'whatsapp', label: 'مسودات واتساب' },
    { key: 'exams', label: 'الامتحانات والدرجات' },
    { key: 'branches', label: 'الفروع' },
    { key: 'portal', label: 'بوابة ولي الأمر' },
  ];

  readonly today = todayIso();
  readonly todayText = dayLabel(this.today);

  readonly home = signal(true);
  readonly pageTitle = signal('الطلاب');

  readonly setupOpen = signal(false);
  readonly setupName = signal('');
  readonly setupPages = signal<string[]>([]);
  readonly setupFlags = signal<string[]>([]);
  readonly palettes = PALETTES;
  readonly setupPalette = signal(PALETTES[0].key);
  readonly setupPrimary = signal(this.theme.primary());
  readonly setupButton = signal(this.theme.button());
  readonly setupFont = signal(this.theme.font());
  readonly setupBusy = signal(false);
  readonly setupError = signal('');

  /** الباليتة المختارة، ودرجاتها هي كل اللي متاح للتعديل اليدوي. */
  readonly activePalette = computed(() => PALETTES.find((item) => item.key === this.setupPalette()) ?? PALETTES[0]);

  readonly isPractice = this.workspace.isPractice;
  readonly roleLabel = computed(
    () => ({ Manager: 'مدير السنتر', Reception: 'الاستقبال', Guardian: 'ولي أمر' })[this.workspace.role() ?? 'Manager'],
  );
  readonly visibleNav = computed(() => {
    const pages = this.workspace.session()?.prefs.pages;
    return pages && pages.length > 0 ? this.nav.filter((n) => pages.includes(n.path)) : this.nav;
  });
  readonly initials = computed(() => this.brand.name().replace('سنتر', '').trim().charAt(0) || 'س');

  constructor() {
    this.brand.load();
    void this.workspace.ready().then(() => this.applySession());

    this.router.events.pipe(filter((e) => e instanceof NavigationEnd)).subscribe(() => {
      const url = this.router.url;
      const path = url.split('?')[0].replace('/', '');
      const item = this.nav.find((n) => n.path === path);
      this.home.set(path === '' || path === 'demo');
      this.pageTitle.set(item?.label ?? 'الطلاب');
      if (path !== '' && path !== 'demo') this.brand.updateTitle();
      if (url.includes('welcome=1')) {
        this.openSetup();
        void this.router.navigate(['/' + (path || 'students')], { replaceUrl: true });
      }
    });
  }

  /** اختيارات الزائر بتتطبق على الجلسة الحالية، من غير ما تبدأ الجلسة من الأول. */
  private applySession(): void {
    const session = this.workspace.session();
    if (!session) return;
    this.theme.setAll({
      primary: session.prefs.primaryColor,
      button: session.prefs.buttonColor,
      font: session.prefs.font,
    });
    if (session.prefs.centreName) this.brand.setPreviewName(session.prefs.centreName);
  }

  openSetup(): void {
    const session = this.workspace.session();
    this.setupName.set(session?.prefs.centreName || this.brand.name());
    this.setupPages.set(session?.prefs.pages ?? this.pageOptions.map((p) => p.key));
    this.setupFlags.set(session?.flags ?? this.flagOptions.map((f) => f.key));
    const palette = PALETTES.find((item) => item.primary === this.theme.primary() && item.button === this.theme.button())
      ?? PALETTES.find((item) => item.shades.includes(this.theme.primary()))
      ?? PALETTES[0];
    this.setupPalette.set(palette.key);
    this.setupPrimary.set(this.theme.primary());
    this.setupButton.set(this.theme.button());
    this.setupFont.set(this.theme.font());
    this.setupError.set('');
    this.setupOpen.set(true);
  }

  closeSetup(): void {
    this.setupOpen.set(false);
  }

  togglePage(key: string): void {
    this.setupPages.update((pages) => (pages.includes(key) ? pages.filter((p) => p !== key) : [...pages, key]));
  }

  toggleFlag(key: string): void {
    this.setupFlags.update((flags) => (flags.includes(key) ? flags.filter((f) => f !== key) : [...flags, key]));
  }

  /** باليتة كاملة بضغطة: اللون الأساسي ولون الأزرار والعناوين مع بعض. */
  pickPalette(palette: Palette): void {
    this.setupPalette.set(palette.key);
    this.setupPrimary.set(palette.primary);
    this.setupButton.set(palette.button);
    this.theme.setAll({ primary: palette.primary, button: palette.button });
  }

  /** تعديل يدوي محدود: درجات من نفس عائلة الباليتة، مش أي لون في الدنيا. */
  pickShade(kind: 'primary' | 'button', value: string): void {
    const colour = normalizeHex(value);
    if (!colour) return;
    if (kind === 'primary') {
      this.setupPrimary.set(colour);
      this.theme.setAll({ primary: colour });
    } else {
      this.setupButton.set(colour);
      this.theme.setAll({ button: colour });
    }
  }

  pickFont(key: string): void {
    this.setupFont.set(key);
    this.theme.setAll({ font: key });
  }

  /** مسار سريع: إعدادات جاهزة من غير أي خطوات. */
  async quickStart(): Promise<void> {
    if (this.setupBusy()) return;
    this.setupBusy.set(true);
    this.setupError.set('');
    try {
      if (!this.workspace.isPractice()) await this.workspace.start('Manager');
      this.applySession();
      this.setupOpen.set(false);
      await this.router.navigate(['/students']);
      this.toast.show('بدأت جلسة تجربة بإعدادات جاهزة');
    } catch {
      this.setupError.set('مش قادر أبدأ جلسة التجربة دلوقتي. جرّب تاني.');
    } finally {
      this.setupBusy.set(false);
    }
  }

  async saveSetup(): Promise<void> {
    if (this.setupBusy()) return;
    const pages = this.setupPages();
    if (pages.length === 0) {
      this.setupError.set('اختار صفحة واحدة على الأقل.');
      return;
    }
    this.setupBusy.set(true);
    this.setupError.set('');
    try {
      if (!this.workspace.isPractice()) await this.workspace.start('Manager');
      await this.workspace.applyPreferences({
        centreName: this.setupName().trim(),
        pages,
        flags: this.setupFlags(),
        primaryColor: this.setupPrimary(),
        buttonColor: this.setupButton(),
        font: this.setupFont(),
      });
      this.applySession();
      this.setupOpen.set(false);
      const path = this.router.url.split('?')[0].replace('/', '');
      if (path === '' || !pages.includes(path)) await this.router.navigate(['/' + pages[0]]);
      this.toast.show('اتطبق التخصيص على جلستك');
    } catch (err) {
      const status = (err as { status?: number } | null)?.status ?? 0;
      const body = (err as { error?: { message?: string } })?.error;
      // status 0 = الشبكة قطعت أو السيرفر كان نايم: منعرضش رسالة المتصفح الخام
      this.setupError.set(status === 0 ? 'السيرفر كان لسه صاحي من النوم. جرّب تاني بعد لحظة.' : (body?.message ?? 'مش قادر أحفظ التخصيص. جرّب تاني.'));
    } finally {
      this.setupBusy.set(false);
    }
  }

  /** إنهاء الجلسة بيقفل جلسة التجربة وبيرجّع الزائر لصفحة التعريف العامة. */
  async leaveSession(): Promise<void> {
    try {
      await this.workspace.leave();
    } catch {
      this.toast.show('مش قادر أقفل الجلسة، جرّب تاني');
      return;
    }
    this.brand.clearPreviewName();
    this.theme.reset();
    this.setupOpen.set(false);
    // replaceUrl عشان زرار الرجوع ما يفتحش صفحة من الجلسة اللي خلصت.
    await this.router.navigate(['/'], { replaceUrl: true });
  }
}
