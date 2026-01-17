import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';

export const jwtInterceptor: HttpInterceptorFn = (req, next) => {
  const router = inject(Router); // Inject Router để chuyển trang

  if (typeof window !== 'undefined') {
    const token = localStorage.getItem('token');
    if (token) {
      req = req.clone({
        setHeaders: { Authorization: `Bearer ${token}` }
      });
    }
  }

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      // Nếu gặp lỗi 401 (Unauthorized) -> Token sai hoặc hết hạn
      if (error.status === 401) {
        // Xóa token cũ
        if (typeof window !== 'undefined') localStorage.removeItem('token');
        // Đá về trang login
        router.navigate(['/login']);
      }
      return throwError(() => error);
    })
  );
};