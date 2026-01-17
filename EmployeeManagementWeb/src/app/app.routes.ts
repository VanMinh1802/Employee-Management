import { Routes } from '@angular/router';
import { EmployeeListComponent } from './components/employee-list/employee-list.component';
import { AddEmployeeComponent } from './components/add-employee/add-employee.component';
import { LoginComponent } from './components/login/login.component';
import { authGuard } from './guards/auth.guard';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: '', redirectTo: 'login', pathMatch: 'full' }, 
  // Vào trang chủ ('') thì tự chuyển sang trang employees
  
  { path: 'employees', component: EmployeeListComponent, canActivate: [authGuard] },
  // Đường dẫn /employees thì hiện danh sách
];