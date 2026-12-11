import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { throwError, timer } from 'rxjs';
import { retry } from 'rxjs/operators';

/**
 * الموقع على استضافة بتنيّم التطبيق لما مفيش زوار، فأول طلب بعد النوم ممكن
 * يرجع شبكة مقطوعة أو 502/503/504. الطلبات اللي مش بتغيّر حاجة بتتعاد لوحدها
 * بنفس الترتيب، والمستخدم بيشوف «بيجهز...» بدل رسالة خطأ.
 */
const RETRYABLE_STATUS = new Set([0, 502, 503, 504]);
const RETRY_DELAYS_MS = [800, 2000, 3500, 5000];

function isSafeToRetry(method: string, url: string): boolean {
  if (method === 'GET') return true;
  return /\/api\/practice\/(start|leave)$/.test(url);
}

export const coldStartRetryInterceptor: HttpInterceptorFn = (req, next) => {
  if (!isSafeToRetry(req.method, req.url)) return next(req);

  return next(req).pipe(
    retry({
      count: RETRY_DELAYS_MS.length,
      delay: (error: unknown, attempt: number) => {
        if (error instanceof HttpErrorResponse && RETRYABLE_STATUS.has(error.status)) {
          return timer(RETRY_DELAYS_MS[attempt - 1] ?? 5000);
        }
        return throwError(() => error);
      },
    }),
  );
};
