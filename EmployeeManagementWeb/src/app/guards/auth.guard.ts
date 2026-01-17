import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

export const authGuard: CanActivateFn = (route, state) => {
  const router = inject(Router);
  
  // Kiểm tra xem đang chạy ở trình duyệt và có token không
  if (typeof window !== 'undefined') {
    const token = localStorage.getItem('token');
    if (token) {
      return true; // Cho phép đi tiếp
    }
  }

  // Nếu không có token -> Đá về trang login
  router.navigate(['/login']);
  return false;
};