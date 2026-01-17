import { Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { map } from 'rxjs/operators';
import { Router } from '@angular/router';
import { jwtDecode } from 'jwt-decode'; // Import thư viện giải mã
  import { environment } from "../../environments/environment";

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private apiUrl = `${environment.apiUrl}/auth`;
  
  // 1. Signal lưu Token hiện tại (để biết đã đăng nhập chưa)
  currentUser = signal<string | null>(null);

  // 2. THÊM MỚI: Signal lưu Role hiện tại (Admin hay User)
  currentRole = signal<string>('');

  constructor(private http: HttpClient, private router: Router) { 
    // Khi F5 lại trang, kiểm tra localStorage
    if (this.isBrowser()) {
      const token = localStorage.getItem('token');
      if (token) {
        this.currentUser.set(token);
        this.decodeToken(token); // <--- Giải mã ngay để lấy lại Role
      }
    }
  }

  login(model: any) {
    return this.http.post<any>(`${this.apiUrl}/login`, model).pipe(
      map((response: any) => {
        const token = response.token;
        if (token) {
          localStorage.setItem('token', token);
          this.currentUser.set(token);
          
          // 3. THÊM MỚI: Giải mã token ngay sau khi login thành công
          this.decodeToken(token);
        }
      })
    );
  }

  logout() {
    localStorage.removeItem('token');
    this.currentUser.set(null);
    this.currentRole.set(''); // <--- Xóa Role khi đăng xuất
    this.router.navigate(['/login']);
  }

  // 4. THÊM MỚI: Hàm giải mã Token để lấy Role
  private decodeToken(token: string) {
    try {
      const decoded: any = jwtDecode(token);
      
      // .NET Identity thường lưu Role dưới cái key dài ngoằng này
      // Hoặc key ngắn là 'role'. Ta kiểm tra cả 2 cho chắc.
      const role = decoded['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] || decoded['role'] || '';
      
      this.currentRole.set(role);
      
      // Console log để bạn kiểm tra xem nó lấy đúng role chưa
      console.log('User Role:', role);
      
    } catch (error) {
      console.error('Lỗi giải mã token', error);
      this.currentRole.set('');
    }
  }

  // 5. THÊM MỚI: Hàm tiện ích để Component kiểm tra nhanh
  isAdmin() {
    return this.currentRole() === 'Admin';
  }

  private isBrowser(): boolean {
    return typeof window !== 'undefined' && typeof localStorage !== 'undefined';
  }
}