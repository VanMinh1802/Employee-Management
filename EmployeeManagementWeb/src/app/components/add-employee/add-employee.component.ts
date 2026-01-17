import { Component, EventEmitter, Input, Output, SimpleChanges, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Employee } from '../../models/employee';
import { EmployeeService } from '../../services/employee';
import {environment} from '../../../environments/environment';

@Component({
  selector: 'app-add-employee',
  imports: [CommonModule, FormsModule], // Nhớ import FormsModule
  templateUrl: './add-employee.html',
  providers: [
    EmployeeService
  ]
})
export class AddEmployeeComponent {
  
  @Input() employeeToEdit: Employee | null = null; // Nhận dữ liệu cần sửa
  @Output() saved = new EventEmitter<void>();
  @Output() cancelled = new EventEmitter<void>();

  avatarPreview: string | null = null;
  // 1. Biến chứa dữ liệu form
  newEmployee: Employee = {
    code: '',
    name: '',
    fullName: '',
    department: '',
    salary: 0,
    avatarUrl: ''
  };

  constructor(
    private employeeService: EmployeeService,
    private cdr: ChangeDetectorRef
  ) {}

  // Hàm này chạy khi input employeeToEdit thay đổi
  ngOnChanges(changes: SimpleChanges): void {
    if (changes['employeeToEdit']) {
      if (this.employeeToEdit) {
        // Nếu có dữ liệu sửa, copy vào form
        this.newEmployee = { ...this.employeeToEdit };
        if (this.newEmployee.avatarUrl) {
            // Loại bỏ '/api' vì ảnh nằm ở root, ghép với đường dẫn từ DB
            // Ví dụ: http://localhost:5055 + /images/avatars/...
            const baseUrl = environment.apiUrl.replace('/api', '');
            this.avatarPreview = `${baseUrl}${this.newEmployee.avatarUrl}`;
        } else {
            this.avatarPreview = null;
        }
      } else {
        // Nếu không có dữ liệu (Add mode), reset form
        this.resetForm();
      }
    }
  }

  onFileSelected(event: any) {
    const file: File = event.target.files[0];
    if (file) {
      // Gọi API Upload ngay lập tức
      this.employeeService.uploadAvatar(file).subscribe({
        next: (response) => {
          // 1. Lưu đường dẫn ảnh vào biến nhân viên (để tí nữa bấm Save nó lưu vào DB)
          this.newEmployee.avatarUrl = response.path;

          // 2. Hiển thị ảnh preview cho đẹp
          const baseUrl = environment.apiUrl.replace('/api', '');
          this.avatarPreview = `${baseUrl}${response.path}`;
          this.cdr.detectChanges();
        },
        error: (err) => alert('Lỗi upload ảnh: ' + err.message)
      });
    }
  }

  // 2. Hàm xử lý nút Lưu
  onSave() {
    if (this.employeeToEdit && this.employeeToEdit.id) {
        // --- CHẾ ĐỘ SỬA ---
        this.employeeService.updateEmployee(this.employeeToEdit.id, this.newEmployee)
            .subscribe({
                next: () => {
                    alert('Cập nhật thành công!');
                    this.saved.emit();
                    this.resetForm();
                },
                error: (err) => {
                  const serverMsg = err.error?.message || err.message || 'Lỗi không xác định';
                  alert('Lỗi cập nhật: ' + serverMsg);
                }
            });
    } else {  
        // --- CHẾ ĐỘ THÊM ---
        this.employeeService.addEmployee(this.newEmployee)
            .subscribe({
                next: () => {
                    alert('Thêm thành công!');
                    this.saved.emit();
                    this.resetForm();
                },
                error: (err) => {
                  const serverMsg = err.error?.message || err.message || 'Lỗi không xác định';
                  alert('Lỗi thêm: ' + serverMsg);
                }
            });
    }
  }

  cancel() {
    this.cancelled.emit();
  }

  resetForm() {
      this.newEmployee = {
        code: '',
        name: '',
        fullName: '',
        department: '',
        salary: 0,
        avatarUrl: ''
    };
    this.avatarPreview = null;
  }
}