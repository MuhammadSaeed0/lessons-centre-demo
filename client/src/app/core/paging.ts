/** عدد الصفوف في الصفحة الواحدة في كل القوايم الطويلة. */
export const PAGE_SIZE = 20;

export function lastPage(total: number, size = PAGE_SIZE): number {
  return Math.max(1, Math.ceil(total / size));
}

/** بيظبط رقم الصفحة على اللي موجود فعلاً، عشان مايفضلش على صفحة فاضية بعد فلتر. */
export function clampPage(page: number, total: number, size = PAGE_SIZE): number {
  const value = Number.isFinite(page) && page > 0 ? Math.floor(page) : 1;
  return Math.min(value, lastPage(total, size));
}

export function pageSlice<T>(rows: T[], page: number, size = PAGE_SIZE): T[] {
  const safe = clampPage(page, rows.length, size);
  return rows.slice((safe - 1) * size, safe * size);
}

/** «1–20 من 64» */
export function pageRange(page: number, total: number, size = PAGE_SIZE): { from: number; to: number } {
  if (total <= 0) return { from: 0, to: 0 };
  const safe = clampPage(page, total, size);
  return { from: (safe - 1) * size + 1, to: Math.min(safe * size, total) };
}

export function readPage(raw: string | null | undefined): number {
  const value = Number.parseInt(raw ?? '', 10);
  return Number.isFinite(value) && value > 0 ? value : 1;
}
