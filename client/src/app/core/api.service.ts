import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AttendanceSheet,
  AttendanceStatus,
  BillingMonth,
  Centre,
  Group,
  MonthlyReport,
  StudentDetail,
  StudentListItem,
} from './models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = '/api';

  centre(): Observable<Centre> {
    return this.http.get<Centre>(`${this.base}/centre`);
  }

  options() {
    return this.http.get<{canWrite: boolean; whatsappUrl: string | null}>(`${this.base}/demo/options`);
  }

  students(search = '', groupId?: number): Observable<StudentListItem[]> {
    const params: string[] = [];
    if (search) {
      params.push(`search=${encodeURIComponent(search)}`);
    }
    if (groupId) {
      params.push(`groupId=${groupId}`);
    }
    const query = params.length ? `?${params.join('&')}` : '';
    return this.http.get<StudentListItem[]>(`${this.base}/students${query}`);
  }

  student(id: number): Observable<StudentDetail> {
    return this.http.get<StudentDetail>(`${this.base}/students/${id}`);
  }

  groups(): Observable<Group[]> {
    return this.http.get<Group[]>(`${this.base}/groups`);
  }

  attendance(groupId?: number, date?: string): Observable<AttendanceSheet> {
    const params: string[] = [];
    if (groupId) {
      params.push(`groupId=${groupId}`);
    }
    if (date) {
      params.push(`date=${date}`);
    }
    const query = params.length ? `?${params.join('&')}` : '';
    return this.http.get<AttendanceSheet>(`${this.base}/attendance${query}`);
  }

  saveAttendance(groupId: number, date: string, rows: { studentId: number; status: AttendanceStatus; note?: string }[]) {
    return this.http.post(`${this.base}/attendance`, { groupId, date, rows });
  }

  billing(month: string): Observable<BillingMonth> {
    return this.http.get<BillingMonth>(`${this.base}/billing?month=${month}`);
  }

  pay(subscriptionId: number, amount: number, method: string, note?: string) {
    return this.http.post(`${this.base}/billing/payments`, { subscriptionId, amount, method, note });
  }

  generateSubscriptions(month: string) {
    return this.http.post(`${this.base}/billing/generate?month=${month}`, {});
  }

  monthlyReport(month: string): Observable<MonthlyReport> {
    return this.http.get<MonthlyReport>(`${this.base}/reports/monthly?month=${month}`);
  }
}
