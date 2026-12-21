import { Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

/**
 * صفحة بيانات الدخول: الزائر بينسخ اليوزر والباسورد ويدخل بيهم موقع النظام.
 * البيانات في مكان واحد هنا — لو اتغيرت، غيّرها هنا وبس.
 */
const DEMO = {
  login: 'DemoAdmin@gmail.com',
  password: 'DemoAdmin00',
  loginUrl: 'https://alnoor-centre.runasp.net/login',
};

@Component({
  selector: 'app-demo-page',
  imports: [RouterLink],
  templateUrl: './demo.page.html',
  styleUrl: './demo.page.css',
})
export class DemoPage {
  protected readonly demo = DEMO;
  /** لو البيانات لسه مكانها، الصفحة بتقول كده بدل ما الزائر ينسخ حاجة غلط. */
  protected readonly ready = !DEMO.login.startsWith('CHANGE-ME');
  protected readonly copied = signal<'login' | 'password' | null>(null);

  protected async copy(which: 'login' | 'password'): Promise<void> {
    const value = which === 'login' ? this.demo.login : this.demo.password;
    const ok = await this.writeClipboard(value);
    if (!ok) return;
    this.copied.set(which);
    setTimeout(() => {
      if (this.copied() === which) this.copied.set(null);
    }, 2000);
  }

  /** النسخ بيشتغل على https، وبيرجع لطريقة قديمة لو المتصفح رافض. */
  private async writeClipboard(value: string): Promise<boolean> {
    try {
      if (navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(value);
        return true;
      }
    } catch {
      // بنكمل على الطريقة التانية
    }
    try {
      const box = document.createElement('textarea');
      box.value = value;
      box.setAttribute('readonly', '');
      box.style.position = 'fixed';
      box.style.opacity = '0';
      document.body.appendChild(box);
      box.select();
      const done = document.execCommand('copy');
      document.body.removeChild(box);
      return done;
    } catch {
      return false;
    }
  }
}
