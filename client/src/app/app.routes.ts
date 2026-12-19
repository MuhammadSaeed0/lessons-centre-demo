import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', title: 'محمد سعيد | مواقع وأنظمة إدارة', loadComponent: () => import('./pages/intro.page').then(m => m.IntroPage) },
  {
    path: 'demo',
    title: 'بيانات دخول الديمو',
    loadComponent: () => import('./pages/demo.page').then((m) => m.DemoPage),
  },
  {
    path: 'students',
    title: 'الطلاب',
    loadComponent: () => import('./pages/students.page').then((m) => m.StudentsPage),
  },
  {
    path: 'groups',
    title: 'المجموعات',
    loadComponent: () => import('./pages/groups.page').then((m) => m.GroupsPage),
  },
  {
    path: 'teachers',
    title: 'المدرسين',
    loadComponent: () => import('./pages/teachers.page').then((m) => m.TeachersPage),
  },
  {
    path: 'catalogue',
    title: 'الصفوف والمواد',
    loadComponent: () => import('./pages/catalogue.page').then((m) => m.CataloguePage),
  },
  {
    path: 'attendance',
    title: 'الحضور',
    loadComponent: () => import('./pages/attendance.page').then((m) => m.AttendancePage),
  },
  {
    path: 'billing',
    title: 'الاشتراكات والمدفوعات',
    loadComponent: () => import('./pages/billing.page').then((m) => m.BillingPage),
  },
  {
    path: 'report',
    title: 'تقرير الشهر',
    loadComponent: () => import('./pages/report.page').then((m) => m.ReportPage),
  },
  // الرابط القديم لمساحة التجربة بقى بيفتح نفس شاشات الديمو.
  { path: 'practice', redirectTo: 'students' },
  { path: '**', redirectTo: 'students' },
];
