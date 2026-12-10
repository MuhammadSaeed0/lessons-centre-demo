export interface FeatureFlag {
  key: string;
  label: string;
  enabled: boolean;
}

export interface Centre {
  id: number;
  name: string;
  slug: string;
  phone?: string;
  address?: string;
  currency: string;
  today: string;
  features: FeatureFlag[];
}

export interface StudentListItem {
  id: number;
  name: string;
  grade: string;
  groups: string[];
  /** حالة الدفع لكل مجموعة في الشهر الحالي: الطالب اللي في ٣ مجموعات عنده ٣ حالات. */
  charges?: { groupId: number; group: string; amount: number; paid: number; remaining: number; status: string; statusText: string }[];
  guardianName: string;
  guardianPhone: string;
  phone?: string;
  isActive: boolean;
  joinedAt: string;
  monthlyTotal: number;
  unpaidMonths: number;
}

export interface StudentDetail {
  id: number;
  name: string;
  grade: string;
  guardianName: string;
  guardianPhone: string;
  phone?: string;
  isActive: boolean;
  joinedAt: string;
  notes?: string;
  groups: { groupId: number; name: string; teacher: string; days: string; time: string; monthlyFee: number }[];
  months: { month: string; group?: string; amount: number; paid: number; remaining: number; status: string }[];
  attendance: { sessions: number; present: number; absent: number; late: number; excused: number; rate: number };
}

export interface Group {
  id: number;
  name: string;
  subject: string;
  grade: string;
  teacherId: number;
  teacher: string;
  teacherPhone: string;
  days: string;
  time: string;
  room?: string;
  monthlyFee: number;
  studentCount: number;
  isActive: boolean;
  /** في جلسة التجربة بس: الطلبة المسجلين في المجموعة. */
  students?: { id: number; name: string; guardianPhone: string }[];
}

export type AttendanceStatus = 'Present' | 'Absent' | 'Late' | 'Excused';

export interface AttendanceRow {
  studentId: number;
  name: string;
  guardianPhone: string;
  status: AttendanceStatus | null;
  note?: string;
}

export interface AttendanceSheet {
  groupId: number;
  groupName: string;
  date: string;
  rows: AttendanceRow[];
  recentDates: string[];
}

export interface PaymentEntry {
  id: number;
  amount: number;
  method: string;
  paidOn: string;
  note: string;
}

export interface SubscriptionRow {
  id: number;
  studentId: number;
  student: string;
  grade: string;
  /** كل صف في الاشتراكات بقى لمجموعة واحدة: الطالب اللي في ٣ مجموعات عليه ٣ صفوف. */
  groupId: number;
  group: string;
  amount: number;
  discount: number;
  paid: number;
  remaining: number;
  status: string;
  lastPaymentOn?: string;
  /** في جلسة التجربة بس: سجل الدفعات على الاشتراك. */
  payments?: PaymentEntry[];
}

export interface BillingMonth {
  month: string;
  expected: number;
  collected: number;
  outstanding: number;
  paidCount: number;
  partialCount: number;
  unpaidCount: number;
  rows: SubscriptionRow[];
}

export interface MonthlyReport {
  month: string;
  centreName: string;
  expected: number;
  collected: number;
  outstanding: number;
  collectionRate: number;
  studentsCount: number;
  activeGroups: number;
  newStudents: number;
  attendance: { sessions: number; records: number; present: number; absent: number; late: number; excused: number; rate: number };
  byGroup: { groupId: number; name: string; teacher: string; students: number; expected: number; collected: number; outstanding: number; attendanceRate: number }[];
  topAbsentees: { studentId: number; student: string; group: string; absences: number; guardianPhone: string }[];
  byMethod: { method: string; total: number }[];
}

// ===== جلسة التجربة =====
export type PracticeRole = 'Manager' | 'Reception' | 'Guardian';

export interface SessionCan {
  students?: boolean;
  groups?: boolean;
  teachers?: boolean;
  payments?: boolean;
  attendance?: boolean;
  whatsapp?: boolean;
  branches?: boolean;
  exams?: boolean;
  flags?: boolean;
}

export interface SessionTeacher {
  id: number;
  name: string;
  phone: string;
  specialty: string;
  isActive: boolean;
  groupCount: number;
  /** عدد الطلبة اللي بيدرّسهم فعلاً (مش مجموع أعداد المجموعات). */
  studentCount: number;
  groups: { id: number; name: string; studentCount: number }[];
}

export interface SessionStudent extends StudentListItem {
  due: number;
  paid: number;
  remaining: number;
  status: string;
  statusText: string;
  /** في جلسة التجربة بس: بداية فترة الصف الحالي. */
  gradeSince?: string;
  /** في جلسة التجربة بس: كل فترات الصفوف، القديمة والحديثة. */
  gradeHistory?: { grade: string; from: string; to?: string | null }[];
  /** في جلسة التجربة بس: اتخرج من آخر صف. */
  graduated?: boolean;
}

export interface SessionNote {
  id: number;
  name: string;
  detail: string;
}

export interface SessionPrefs {
  centreName: string;
  pages: string[];
  primaryColor: string;
  buttonColor: string;
  font: string;
}

export interface SessionInfo {
  role: PracticeRole;
  today: string;
  month: string;
  prefs: SessionPrefs;
  flags: string[];
  can: SessionCan;
  subjects: string[];
  grades: string[];
  /** ترتيب الصفوف من الأصغر للأكبر، زي ما هو مسجل في السنتر. */
  gradeLadder?: string[];
  students: SessionStudent[];
  groups: Group[];
  teachers: SessionTeacher[];
  branches: SessionNote[];
  exams: SessionNote[];
  whatsapp: SessionNote[];
  activity: { at: string; text: string }[];
}
