import { Injectable, signal } from '@angular/core';

export interface FontOption {
  key: string;
  label: string;
  stack: string;
}

export interface Appearance {
  primary: string;
  button: string;
  font: string;
}

export const DEFAULT_APPEARANCE: Appearance = { primary: '#0d9488', button: '#0f766e', font: 'plex' };

/**
 * باليتات جاهزة: كل واحدة لون أساسي ولون أزرار وعناوين من نفس العائلة،
 * متظبطة مع بعضها عشان الشكل يطلع راقي مش صارخ. الزائر بيختار واحدة بضغطة.
 */
export interface Palette {
  key: string;
  name: string;
  note: string;
  primary: string;
  button: string;
  heading: string;
  /** درجات من نفس العائلة، للتعديل اليدوي المحدود. */
  shades: string[];
}

export const PALETTES: Palette[] = [
  {
    key: 'teal',
    name: 'تركواز هادي',
    note: 'الأصلي · مريح للعين وواضح',
    primary: '#0d9488',
    button: '#0f766e',
    heading: '#115e59',
    shades: ['#0d9488', '#0f766e', '#115e59', '#14b8a6'],
  },
  {
    key: 'navy',
    name: 'كحلي رسمي',
    note: 'شكل مؤسسي مرتب',
    primary: '#1d4ed8',
    button: '#1e3a8a',
    heading: '#172554',
    shades: ['#1d4ed8', '#1e40af', '#1e3a8a', '#2563eb'],
  },
  {
    key: 'plum',
    name: 'بنفسجي فخم',
    note: 'غامق وله حضور',
    primary: '#6d28d9',
    button: '#4c1d95',
    heading: '#2e1065',
    shades: ['#6d28d9', '#5b21b6', '#4c1d95', '#7c3aed'],
  },
  {
    key: 'olive',
    name: 'زيتوني دافي',
    note: 'طبيعي وهادي',
    primary: '#4d7c0f',
    button: '#3f6212',
    heading: '#365314',
    shades: ['#4d7c0f', '#3f6212', '#365314', '#65a30d'],
  },
  {
    key: 'burgundy',
    name: 'نبيتي أنيق',
    note: 'دافي وواضح',
    primary: '#9f1239',
    button: '#881337',
    heading: '#4c0519',
    shades: ['#9f1239', '#881337', '#4c0519', '#be123c'],
  },
  {
    key: 'slate',
    name: 'رمادي دخاني',
    note: 'محايد مع لمسة أزرق',
    primary: '#334155',
    button: '#1e293b',
    heading: '#0f172a',
    shades: ['#334155', '#1e293b', '#0f172a', '#475569'],
  },
  {
    key: 'amber',
    name: 'عسلي دافي',
    note: 'مشرق من غير ما يصرخ',
    primary: '#b45309',
    button: '#92400e',
    heading: '#78350f',
    shades: ['#b45309', '#92400e', '#78350f', '#d97706'],
  },
];

const KEY = 'lesson-centre-appearance';
const WHITE = '#ffffff';
const INK = '#0f172a';

interface Rgb {
  r: number;
  g: number;
  b: number;
}

/** يقبل #abc أو #aabbcc أو abc من غير علامة، ويرجع دايمًا #aabbcc صغيرة. */
export function normalizeHex(value: string | null | undefined): string | null {
  if (!value) return null;
  let text = value.trim().toLowerCase();
  if (!text.startsWith('#')) text = '#' + text;
  if (/^#[0-9a-f]{3}$/.test(text)) {
    text = '#' + text[1] + text[1] + text[2] + text[2] + text[3] + text[3];
  }
  return /^#[0-9a-f]{6}$/.test(text) ? text : null;
}

function rgb(hex: string): Rgb {
  const value = normalizeHex(hex) ?? WHITE;
  return {
    r: parseInt(value.slice(1, 3), 16),
    g: parseInt(value.slice(3, 5), 16),
    b: parseInt(value.slice(5, 7), 16),
  };
}

function toHex(colour: Rgb): string {
  const part = (n: number) => Math.max(0, Math.min(255, Math.round(n))).toString(16).padStart(2, '0');
  return '#' + part(colour.r) + part(colour.g) + part(colour.b);
}

function mix(from: string, to: string, amount: number): string {
  const a = rgb(from);
  const b = rgb(to);
  return toHex({
    r: a.r + (b.r - a.r) * amount,
    g: a.g + (b.g - a.g) * amount,
    b: a.b + (b.b - a.b) * amount,
  });
}

function luminance(colour: string): number {
  const { r, g, b } = rgb(colour);
  const channel = (value: number) => {
    const s = value / 255;
    return s <= 0.03928 ? s / 12.92 : Math.pow((s + 0.055) / 1.055, 2.4);
  };
  return 0.2126 * channel(r) + 0.7152 * channel(g) + 0.0722 * channel(b);
}

/** نسبة التباين بين لونين زي ما WCAG بتحسبها. */
export function contrast(a: string, b: string): number {
  const first = luminance(a);
  const second = luminance(b);
  const light = Math.max(first, second);
  const dark = Math.min(first, second);
  return (light + 0.05) / (dark + 0.05);
}

/** أبيض ولا غامق؟ الأبيض بيفضل ما دام ليه تباين كافي، وإلا بنقلب على الغامق. */
function readableOn(background: string, floor: number): string {
  return contrast(background, WHITE) >= floor ? WHITE : INK;
}

/** يقرّب اللون من الهدف لحد ما يوصل لنسبة تباين كافية، عشان النص يفضل مقروء. */
function atLeast(colour: string, against: string, ratio: number, target: string): string {
  let result = colour;
  for (let step = 0; step < 25 && contrast(result, against) < ratio; step++) {
    result = mix(result, target, 0.1);
  }
  return result;
}

/** الثيم بيتغير فورًا على مستوى الصفحة، وكل زائر بيحتفظ باختياره في التبويب بتاعه. */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  /** الخطوط كلها مستضافة على السيرفر نفسه، مفيش طلب لجوجل. */
  readonly fonts: FontOption[] = [
    { key: 'plex', label: 'IBM Plex Sans Arabic', stack: "'Plex Arabic', 'Segoe UI', Tahoma, Arial, sans-serif" },
    { key: 'cairo', label: 'Cairo', stack: "'Cairo', 'Plex Arabic', 'Segoe UI', Tahoma, sans-serif" },
    { key: 'tajawal', label: 'Tajawal', stack: "'Tajawal', 'Plex Arabic', 'Segoe UI', Tahoma, sans-serif" },
    { key: 'amiri', label: 'Amiri (نسخي)', stack: "'Amiri', 'Traditional Arabic', 'Times New Roman', serif" },
    { key: 'kufi', label: 'Noto Kufi Arabic', stack: "'Noto Kufi Arabic', 'Plex Arabic', 'Segoe UI', sans-serif" },
  ];

  readonly primary = signal(DEFAULT_APPEARANCE.primary);
  readonly button = signal(DEFAULT_APPEARANCE.button);
  readonly font = signal(DEFAULT_APPEARANCE.font);

  constructor() {
    this.setAll(this.read());
  }

  fontStack(key: string): string {
    return (this.fonts.find((option) => option.key === key) ?? this.fonts[0]).stack;
  }

  /** بياخد أي جزء من الاختيار ويطبّقه، وأي قيمة مش مفهومة بترجع للافتراضي. */
  setAll(next: Partial<Appearance>): void {
    const primary = normalizeHex(next.primary) ?? this.primary();
    const button = normalizeHex(next.button) ?? this.button();
    const font = this.fonts.some((option) => option.key === next.font) ? (next.font as string) : this.font();
    this.primary.set(primary);
    this.button.set(button);
    this.font.set(font);
    this.paint({ primary, button, font });
    try {
      sessionStorage.setItem(KEY, JSON.stringify({ primary, button, font }));
    } catch {
      /* التبويب بيشتغل من غير تخزين */
    }
  }

  reset(): void {
    this.setAll(DEFAULT_APPEARANCE);
  }

  /** كل الألوان المشتقة بتتحسب هنا: النص على الزرار، والحدود، والهوفر، والصبغة الفاتحة. */
  private paint(appearance: Appearance): void {
    const root = document.documentElement;
    const primary = appearance.primary;
    const button = appearance.button;

    const onBrand = readableOn(primary, 3);
    let brandSoft = mix(primary, WHITE, 0.88);
    if (contrast(brandSoft, WHITE) < 1.06) brandSoft = mix(brandSoft, INK, 0.1);
    // لون العناوين بييجي من نفس الباليتة المختارة، وبيفضل مظبوط للتباين مهما كان.
    const palette = PALETTES.find((item) => item.primary === primary && item.button === button)
      ?? PALETTES.find((item) => item.shades.includes(primary));
    const brandInk = atLeast(palette?.heading ?? primary, brandSoft, 4.5, '#000000');
    const brandShade = mix(primary, onBrand, 0.16);

    // نص الزرار لازم يوصل ٤.٥:١ عشان يفضل مقروء مهما كان اللون اللي اختاره الزائر.
    const onButton = readableOn(button, 4.5);
    const buttonHover = mix(button, onButton === WHITE ? INK : WHITE, 0.14);
    const buttonLine = atLeast(button, WHITE, 1.4, '#000000');

    root.style.setProperty('--brand', primary);
    root.style.setProperty('--brand-dark', brandInk);
    root.style.setProperty('--brand-soft', brandSoft);
    root.style.setProperty('--brand-shade', brandShade);
    root.style.setProperty('--on-brand', onBrand);

    root.style.setProperty('--btn', button);
    root.style.setProperty('--btn-dark', buttonHover);
    root.style.setProperty('--btn-line', buttonLine);
    root.style.setProperty('--on-btn', onButton);

    const stack = this.fontStack(appearance.font);
    root.style.setProperty('--font-body', stack);
    root.style.setProperty('--font-head', stack);
    root.setAttribute('data-font', appearance.font);
  }

  private read(): Appearance {
    try {
      const stored = JSON.parse(sessionStorage.getItem(KEY) ?? 'null') as Partial<Appearance> | null;
      return {
        primary: normalizeHex(stored?.primary) ?? DEFAULT_APPEARANCE.primary,
        button: normalizeHex(stored?.button) ?? DEFAULT_APPEARANCE.button,
        font: this.fonts.some((option) => option.key === stored?.font) ? (stored?.font as string) : DEFAULT_APPEARANCE.font,
      };
    } catch {
      return { ...DEFAULT_APPEARANCE };
    }
  }
}
