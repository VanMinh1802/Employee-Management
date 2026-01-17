import { HttpClient, HttpResponse } from "@angular/common/http";
import { Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { Employee } from "../models/employee";
import { environment } from "../../environments/environment";

@Injectable()
export class EmployeeService {
  //Duong dan API Backend
  private apiUrl = `${environment.apiUrl}/employees`;

  //Inject HttpClient de goi API
  constructor(private http: HttpClient) { }

  //Lay danh sach nhan vien
  getEmployees(page: number, pageSize: number): Observable<HttpResponse<Employee[]>> {
    const params = {
      pageNumber: page.toString(),
      pageSize: pageSize.toString()
    };
    return this.http.get<Employee[]>(this.apiUrl, { params: params, observe: 'response' });
  }

  //Them nhan vien
  addEmployee(employee: Employee): Observable<Employee>
  {
    return this.http.post<Employee>(this.apiUrl, employee);
  }

  //Sua nhan vien
  updateEmployee(id: string, employee: Employee): Observable<void>
  {
    return this.http.put<void>(`${this.apiUrl}/${id}`, employee);
  }

  //xoa nhan vien
  deleteEmployee(id: string): Observable<void>
  {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }

  //upload avatar
  uploadAvatar(file: File): Observable<{path: string}>{
    const formData = new FormData();
    formData.append('file', file);//
    
    return this.http.post<{path: string}>(`${this.apiUrl}/upload-avatar`, formData);
  }
}