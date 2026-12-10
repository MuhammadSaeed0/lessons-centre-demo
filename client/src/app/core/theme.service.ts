import { Injectable, signal } from '@angular/core';

export interface ThemeOption {
  key: string;
  label: string;
  swatch: string;
  shape?: 'round' | 'square' | 'pill';
}

const KEY = 'lesson-centre-theme';

/** الثيم بيتغير فورًا على مستوى الصفحة، وكل زائر بيحتفظ باختياره في التبويب بتاعه. */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  readonly themes: ThemeOption[] = [
    { key: 'teal', label: 'تركواز', swatch: '#0d9488' },
    { key: 'blue', label: 'أزرق', swatch: '#2563eb' },
    { key: 'violet', label: 'بنفسجي', swatch: '#7c3aed' },
    { key: 'amber', label: 'عسلي', swatch: '#b45309' },
    { key: 'graphite', label: 'رمادي', swatch: '#334155' },
    { key: 'dark', label: 'ليلي', swatch: '#0b1220' },
    { key: 'sharp', label: 'حواف حادة', swatch: '#111827', shape: 'square' },
    { key: 'soft', label: 'دوائر ناعمة', swatch: '#14b8a6', shape: 'pill' },
    { key: 'paper', label: 'ورقي', swatch: '#8a5a2b', shape: 'square' },
  ];

  readonly current = signal(this.read());

  constructor() {
    this.apply(this.current());
  }

  set(theme: string): void {
    if (!this.themes.some((t) => t.key === theme)) return;
    this.current.set(theme);
    this.apply(theme);
    try {
      sessionStorage.setItem(KEY, theme);
    } catch {
      /* التبويب بيشتغل من غير تخزين */
    }
  }

  private apply(theme: string): void {
    document.documentElement.setAttribute('data-theme', theme);
  }

  private read(): string {
    try {
      return sessionStorage.getItem(KEY) || 'teal';
    } catch {
      return 'teal';
    }
  }
}
