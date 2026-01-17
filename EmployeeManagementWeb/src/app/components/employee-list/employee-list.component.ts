import { Component, OnInit, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { EmployeeService } from '../../services/employee';
import { Employee } from '../../models/employee'; 
import { AddEmployeeComponent } from '../add-employee/add-employee.component';
import { TableModule } from 'primeng/table';
import { DrawerModule } from 'primeng/drawer';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-employee-list',
  imports: [
    DecimalPipe,
    AddEmployeeComponent,
    TableModule,
    DrawerModule
  ],
  providers: [
    EmployeeService,
  ],
  templateUrl: './employee-list.html',
  styleUrl: './employee-list.css',
})
export class EmployeeListComponent implements OnInit {

  //Bien chua du lieu danh sach nhan vien
  //employees: Employee[] = [];
  employees$ = signal<Employee[]>([]);

  // State cho phan trang
  totalRecords = signal(0);
  pageSize = 5;
  pageIndex = 0; // Trang hien tai (0-based)

  //jnject service
  constructor(
    private employeeService: EmployeeService,
    public authService: AuthService,
    private router: Router
  ) {};

  //ham nay chay khi component vau hien len
  ngOnInit(): void {
    this.loadEmployeesLazy({ first: 0, rows: this.pageSize });
  }

  loadEmployeesLazy(event: any): void {
    this.pageIndex = event.first / event.rows;
    this.pageSize = event.rows;

    this.employeeService.getEmployees(this.pageIndex + 1, this.pageSize).subscribe({
      next: (response) => {
        this.employees$.set(response.body || []);

        // Doc header X-Pagination
        const paginationHeader = response.headers.get('X-Pagination');
        console.log('Full Response Headers:', response.headers.keys());
        console.log('X-Pagination Header:', paginationHeader);
        
        if (paginationHeader) {
          const metadata = JSON.parse(paginationHeader);
          this.totalRecords.set(metadata.totalCount);
          console.log('Total Records Updated:', this.totalRecords());
        } else {
          console.warn('X-Pagination header missing!');
        }
      },
      error: (e) => console.error(e)
    });
  }

  fetchEmployees(): void {
    // Reload trang hien tai
    this.loadEmployeesLazy({ first: this.pageIndex * this.pageSize, rows: this.pageSize });
  }

  isDrawerOpen = signal(false);

  openDrawer() {
    this.isDrawerOpen.set(true);
  }

  closeDrawer() {
    this.isDrawerOpen.set(false);
  }

  onEmployeeSaved() {
    this.closeDrawer();
    this.fetchEmployees(); // Refresh list
  }

  // State nhận viên đang sửa
  selectedEmployee = signal<Employee | null>(null);

  editEmployee(emp: Employee) {
    this.selectedEmployee.set(emp);
    this.openDrawer();
  }

  onAddNew() {
    this.selectedEmployee.set(null);
    this.openDrawer();
  }

  deleteEmployee(id: string) {
  if (confirm('Bạn có chắc chắn muốn xóa nhân viên này không?')) {
    this.employeeService.deleteEmployee(id).subscribe({
      next: () => {
        alert('Đã xóa thành công!');
        this.fetchEmployees(); // Tải lại danh sách
      },
      error: (err) => {
        console.error(err);
        alert('Lỗi khi xóa!');
      }
    });
  }
}

  logout() {
    this.authService.logout();
    this.router.navigate(['/login']);
  }

}
