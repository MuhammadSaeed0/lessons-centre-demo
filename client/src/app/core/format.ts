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

/** "الصف الثالث الإعدادي" → "تالتة إعدادي"، ولو الاسم مش على الشكل ده بيفضل زي ما هو. */
const ORDINALS: Record<string, string> = {
  'الأول': 'أولى',
  'الثاني': 'تانية',
  'الثالث': 'تالتة',
  'الرابع': 'رابعة',
  'الخامس': 'خامسة',
  'السادس': 'سادسة',
};

const STAGES: Record<string, string> = {
  'الإعدادي': 'إعدادي',
  'الثانوي': 'ثانوي',
  'الابتدائي': 'ابتدائي',
};

export function shortGrade(grade: string): string {
  let text = (grade ?? '').trim();
  if (text.startsWith('الصف ')) {
    text = text.slice(5).trim();
  }
  return text
    .split(/\s+/)
    .map((word) => ORDINALS[word] ?? STAGES[word] ?? word)
    .join(' ');
}

/** اسم المجموعة زي ما بيتكتب: المادة · الصف · المدرس */
export function groupName(subject: string, grade: string, teacher: string): string {
  return [subject, shortGrade(grade), teacher]
    .map((part) => (part ?? '').trim())
    .filter((part) => part.length > 0)
    .join(' · ');
}

export function shiftMonth(month: string, delta: number): string {
  const [y, m] = month.split('-').map((p) => parseInt(p, 10));
  const dt = new Date(y, (m ?? 1) - 1 + delta, 1);
  return `${dt.getFullYear()}-${`${dt.getMonth() + 1}`.padStart(2, '0')}`;
}
