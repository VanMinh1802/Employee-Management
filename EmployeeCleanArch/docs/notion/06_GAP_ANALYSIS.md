# 🎯 Gap Analysis & Roadmap

---

## 🔴 CRITICAL — BUG Phải Fix Ngay

| # | Module | Vấn đề | Giải pháp |
|---|--------|--------|-----------|
| BUG-1 | 💰 Payroll | BHXH/BHYT/BHTN tính trên grossIncome thay vì baseSalary → sai quy định VN | Đổi: insuranceSalary = Math.Min(baseSalary, cap) |
| BUG-2 | 💰 Payroll | TotalDeductions luôn = 0, không được gán | Gán: TotalDeductions = bhxh + bhyt + bhtn + tax + debt |
| BUG-3 | 🌴 Leave | Tạo đơn không check số dư → NV xin 100 ngày cũng được | Thêm check CurrentBalance >= requestDays |
| BUG-4 | 🌴 Leave | Sửa đơn đã Approved/Rejected → sai lệch dữ liệu | Thêm check Status == "Pending" |
| BUG-5 | ⏰ Attendance | OT Team Summary tính WorkingHours - 8, khác logic chính | Đổi: Sum(l.OvertimeHours) |
| BUG-6 | 🔐 Auth | Register không check email trùng → login bằng email lỗi | Thêm FindByEmailAsync check |

---

## 🟡 HIGH — Thiếu Sót Quan Trọng

| # | Module | Vấn đề | Giải pháp |
|---|--------|--------|-----------|
| MISS-1 | 🔐 Auth | Login không check user bị khóa (IsActive=false) | Thêm check !user.IsActive |
| MISS-2 | 👤 HR | Password hardcoded "Welcome@2025" | Generate random hoặc từ config |
| MISS-3 | 🌴 Leave | Tạo đơn không check overlap (trùng ngày) | Thêm ExistsOverlapAsync |
| MISS-4 | 🌴 Leave | Approve không ghi ApprovedBy | Gán ApprovedBy từ currentUser |
| MISS-5 | 🌴 Leave | Accrual filter Status=="Active" nhưng entity dùng "Probation"/"Official" | Sửa filter |
| MISS-6 | ⚙️ Code | LeaveAccrualBackgroundService đăng ký 2 lần | Bỏ 1 chỗ |

---

## 🟠 MEDIUM — Cải Thiện

| # | Module | Vấn đề | Giải pháp |
|---|--------|--------|-----------|
| IMP-1 | 🏢 Org | Delete Dept/Position không check references | Check employee/child trước khi xóa |
| IMP-2 | 🏢 Org | DepartmentTree hiển thị ManagerId thay vì tên | Join với Employee lấy FullName |
| IMP-3 | 👤 HR | Delete Employee không cleanup data liên quan | Implement EmployeeDeletedEvent handler |
| IMP-4 | 🌴 Leave | Cancel đơn Approved không hoàn phép | Gọi RefundDaysAsync |
| IMP-5 | ⏰ Attendance | Team Summary lấy ALL employees | Filter theo manager's subordinates |
| IMP-6 | 💰 Payroll | Bonus field chưa bao giờ được gán | Implement bonus logic |

---

## 🔵 LOW — Tính Năng Mới

| # | Mô tả | Priority |
|---|-------|---------|
| NEW-1 | Hoàn thiện module Recruitment (Services, APIs, Workflow) | P2 |
| NEW-2 | Refresh Token mechanism | P2 |
| NEW-3 | Forgot/Reset Password | P2 |
| NEW-4 | Implement Sandwich Rule logic | P3 |
| NEW-5 | Carry Forward year-end automation | P3 |
| NEW-6 | Xuất phiếu lương PDF | P3 |
| NEW-7 | Báo cáo tổng hợp thuế TNCN năm | P3 |
| NEW-8 | Dashboard thống kê tổng quan | P3 |
| NEW-9 | Notification system (email/in-app) | P3 |
| NEW-10 | Export Excel cho các danh sách | P3 |

---

## 📅 ROADMAP — Lộ Trình Phát Triển

### Phase 1: Bug Fix & Security (1–2 tuần)

Mục tiêu: Fix tất cả BUG nghiêm trọng, đảm bảo data integrity.

- [ ] BUG-1: Fix BHXH/BHYT/BHTN tính trên baseSalary
- [ ] BUG-2: Fix TotalDeductions = 0
- [ ] BUG-3: Leave — check balance trước khi tạo
- [ ] BUG-4: Leave — block sửa đơn đã Approved/Rejected
- [ ] BUG-5: Fix OT trong Team Summary
- [ ] BUG-6: Auth — check email trùng
- [ ] MISS-1: Auth — check user disabled khi Login
- [ ] MISS-2: HR — bỏ hardcoded password
- [ ] MISS-6: Fix DI đăng ký trùng

### Phase 2: Business Logic Enhancement (2–3 tuần)

Mục tiêu: Hoàn thiện nghiệp vụ, tăng tính chính xác.

- [ ] MISS-3: Leave — overlap check
- [ ] MISS-4: Leave — ghi ApprovedBy
- [ ] MISS-5: Leave — fix accrual filter
- [ ] IMP-1: Organization — delete reference check
- [ ] IMP-2: Organization — hiển thị tên Manager
- [ ] IMP-3: HR — employee deletion cleanup handler
- [ ] IMP-4: Leave — refund days khi cancel Approved
- [ ] IMP-5: Attendance — filter team theo manager

### Phase 3: New Features (3–4 tuần)

Mục tiêu: Mở rộng tính năng, tăng trải nghiệm.

- [ ] NEW-1: Hoàn thiện module Recruitment
- [ ] NEW-2: Refresh Token
- [ ] NEW-3: Forgot/Reset Password
- [ ] NEW-6: Export phiếu lương PDF
- [ ] NEW-10: Export Excel
- [ ] NEW-8: Dashboard thống kê

### Phase 4: Advanced Features (4+ tuần)

Mục tiêu: Tính năng nâng cao.

- [ ] NEW-4: Sandwich Rule
- [ ] NEW-5: Carry Forward automation
- [ ] NEW-7: Báo cáo thuế TNCN năm
- [ ] NEW-9: Notification system

---

## 📊 Non-Functional Requirements

### Bảo mật

| Yêu cầu | Status |
|---------|--------|
| JWT Authentication | ✅ |
| Role-based Authorization | ✅ |
| Password Hashing (Identity) | ✅ |
| CORS Configuration | ✅ |
| BankDetails Access Control | ✅ |
| Input Validation (FluentValidation) | ✅ |
| Rate Limiting | ❌ |
| Data Encryption at Rest | ❌ |

### Khả năng bảo trì

| Yêu cầu | Status |
|---------|--------|
| Clean Architecture | ✅ |
| CQRS Pattern (MediatR) | ✅ |
| Unit of Work Pattern | ✅ |
| Event-Driven Architecture | ✅ |
| Soft Delete | ✅ |
| Optimistic Concurrency | ✅ |
| Unit Tests | ❌ |
| Integration Tests | ❌ |

---

## 📈 Thống Kê Tổng Quan

| Metric | Số lượng |
|--------|---------|
| Tổng modules | 8 (7 hoàn thiện + 1 chưa) |
| Tổng entities | 15+ |
| Tổng API endpoints | 40+ |
| Business rules đã implement | ~35 |
| Business rules chưa implement | ~15 |
| BUG cần fix | 6 |
| Thiếu sót cần bổ sung | 6 |
| Cải thiện cần làm | 6 |
| Tính năng mới | 10 |
