/** أدوات عرض بسيطة: فلوس، شهور، أيام. */

const MONTHS = [
  'يناير', 'فبراير', 'مارس', 'أبريل', 'مايو', 'يونيو',
  'يوليو', 'أغسطس', 'سبتمبر', 'أكتوبر', 'نوفمبر', 'ديسمبر',
];

const WEEKDAYS = ['الأحد', 'الاثنين', 'الثلاثاء', 'الأربعاء', 'الخميس', 'الجمعة', 'السبت'];

export function money(value: number | null | undefined): string {
  const n = Number(value ?? 0);
  return `${new Intl.NumberFormat('en-US', { maximumFractionDigits: 2 }).format(n)} ج.م`;
}

export function num(value: number | null | undefined): string {
  return new Intl.NumberFormat('en-US').format(Number(value ?? 0));
}

/** "2026-12" أو "2026-12-01" → "ديسمبر 2026" */
export function monthLabel(month: string): string {
  const [y, m] = month.split('-').map((p) => parseInt(p, 10));
  return `${MONTHS[(m ?? 1) - 1]} ${y}`;
}

/** "2026-12-10" → "الأربعاء 10 ديسمبر" */
export function dayLabel(date: string): string {
  if (!date) {
    return '';
  }
  const [y, m, d] = date.split('-').map((p) => parseInt(p, 10));
  const dt = new Date(y, (m ?? 1) - 1, d ?? 1);
  return `${WEEKDAYS[dt.getDay()]} ${d} ${MONTHS[(m ?? 1) - 1]}`;
}

export function todayIso(): string {
  const now = new Date();
  const m = `${now.getMonth() + 1}`.padStart(2, '0');
  const d = `${now.getDate()}`.padStart(2, '0');
  return `${now.getFullYear()}-${m}-${d}`;
}

export function thisMonth(): string {
  const now = new Date();
  return `${now.getFullYear()}-${`${now.getMonth() + 1}`.padStart(2, '0')}`;
}

export function shiftMonth(month: string, delta: number): string {
  const [y, m] = month.split('-').map((p) => parseInt(p, 10));
  const dt = new Date(y, (m ?? 1) - 1 + delta, 1);
  return `${dt.getFullYear()}-${`${dt.getMonth() + 1}`.padStart(2, '0')}`;
}
