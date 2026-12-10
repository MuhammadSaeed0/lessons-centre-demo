import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BrandService } from '../core/brand.service';

@Component({selector: 'app-intro', imports: [RouterLink], templateUrl: './intro.page.html', styleUrl: './intro.page.css'})
export class IntroPage {
  protected readonly brand = inject(BrandService);

  /** روابط الصفحة بتتحرك بنفسها، لأن التوجيه في Angular مش بيعمل سكرول للـanchor. */
  protected jump(event: Event, id: string): void {
    event.preventDefault();
    document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  protected readonly examples = [
    { id: 'students', num: '01', window: 'الطلاب', label: 'الطلاب والمجموعات', text: 'دور على أي طالب وشوف مجموعاته واشتراكاته في صفحة واحدة.', image: 'sample-students.webp' },
    { id: 'attendance', num: '02', window: 'الحضور', label: 'الحضور والغياب', text: 'افتح كشف أي مجموعة وشوف حالة الحضور حسب التاريخ.', image: 'sample-attendance.webp' },
    { id: 'billing', num: '03', window: 'الاشتراكات', label: 'المدفوعات والتقارير', text: 'اعرف المطلوب والمحصّل والمتبقي، وراجع تقرير الشهر.', image: 'sample-report.webp' },
  ];

  protected readonly addons = [
    'تنبيهات واتساب لأولياء الأمور',
    'بوابة ولي الأمر',
    'امتحانات ودرجات',
    'إدارة أكتر من فرع',
  ];
}
