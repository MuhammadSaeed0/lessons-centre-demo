import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BrandService } from '../core/brand.service';

@Component({selector: 'app-intro', imports: [RouterLink], templateUrl: './intro.page.html', styleUrl: './intro.page.css'})
export class IntroPage {
  protected readonly brand = inject(BrandService);

  protected showAddons(event: Event): void {
    event.preventDefault();
    document.getElementById('custom')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  protected readonly examples = [
    { id: 'students', label: 'الطلاب والمجموعات', text: 'دور على أي طالب وشوف مجموعاته واشتراكاته في صفحة واحدة.', image: 'sample-students.webp' },
    { id: 'attendance', label: 'الحضور والغياب', text: 'افتح كشف أي مجموعة وشوف حالة الحضور حسب التاريخ.', image: 'sample-attendance.webp' },
    { id: 'billing', label: 'المدفوعات والتقارير', text: 'اعرف المطلوب والمحصّل والمتبقي، وراجع تقرير الشهر.', image: 'sample-report.webp' },
  ];
}
