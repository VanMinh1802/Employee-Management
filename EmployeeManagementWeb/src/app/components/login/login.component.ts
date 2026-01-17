import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';

// PrimeNG imports
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { ButtonModule } from 'primeng/button';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule, CardModule, InputTextModule, PasswordModule, ButtonModule, ToastModule],
  providers: [MessageService],
  templateUrl: './login.component.html',
  styles: [`
    :host { display: block; height: 100vh; background-color: #f3f4f6; }
  `]
})
export class LoginComponent {
  model: any = {};
  loading = false;

  constructor(
    private authService: AuthService, 
    private router: Router,
    private messageService: MessageService
  ) {}

  login() {
    this.loading = true;
    this.authService.login(this.model).subscribe({
      next: () => {
        // Đăng nhập thành công -> Chuyển về trang nhân viên
        this.router.navigate(['/employees']);
      },
      error: (err) => {
        this.loading = false;
        this.messageService.add({
          severity:'error', 
          summary:'Đăng nhập thất bại', 
          detail: err.error || 'Sai tài khoản hoặc mật khẩu'
        });
      }
    });
  }
}