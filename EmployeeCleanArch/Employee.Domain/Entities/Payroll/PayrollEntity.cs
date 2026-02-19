using Employee.Domain.Entities.Common;

namespace Employee.Domain.Entities.Payroll
{
  public class PayrollEntity : BaseEntity // 👉 Nâng cấp lên Auditable để lưu CreatedBy/CreatedAt
  {
    public string EmployeeId { get; set; } = string.Empty;
    public string Month { get; set; } = string.Empty; // Format: 02-2026

    // ==========================================
    // 1. SNAPSHOT THU NHẬP (Lưu cứng tại thời điểm tính)
    // ==========================================
    public decimal BaseSalary { get; set; }
    public decimal Allowances { get; set; }

    // 👉 Bổ sung 2 trường này để khớp với DTO/Mapper
    public decimal Bonus { get; set; }
    public decimal OvertimePay { get; set; }
    public double OvertimeHours { get; set; }

    // ==========================================
    // 2. SỐ LIỆU CÔNG (Attendance Data)
    // ==========================================
    public double TotalWorkingDays { get; set; }  // Công chuẩn
    public double ActualWorkingDays { get; set; } // Công thực tế
    public double UnpaidLeaveDays { get; set; }   // Nghỉ không lương
    public double PayableDays { get; set; }       // Công tính lương

    // ==========================================
    // 3. KẾT QUẢ TÍNH TOÁN (Calculations)
    // ==========================================
    public decimal GrossIncome { get; set; } // Tổng thu nhập trước thuế

    // --- Chi tiết khấu trừ (Giữ lại từ code cũ của bạn - Rất tốt) ---
    public decimal SocialInsurance { get; set; }       // BHXH (8%)
    public decimal HealthInsurance { get; set; }       // BHYT (1.5%)
    public decimal UnemploymentInsurance { get; set; } // BHTN (1%)
    public decimal PersonalIncomeTax { get; set; }     // Thuế TNCN

    // 👉 Sửa logic: Nên lưu vào DB thay vì computed property (=>)
    // Lý do: Để dễ dàng query bằng LINQ (VD: Tìm ai bị trừ lương > 5tr)
    public decimal TotalDeductions { get; set; }

    // Debt (Negative Salary) Handling (Phase 11)
    public decimal DebtAmount { get; set; } // Số tiền nợ (nếu âm, chuyển sang tháng sau)
    public decimal DebtPaid { get; set; }   // Số tiền nợ đã trả trong kỳ này (lấy từ DebtAmount tháng trước)

    public decimal FinalNetSalary { get; set; } // Thực lĩnh

    // ==========================================
    // 4. TRẠNG THÁI
    // ==========================================
    public string Status { get; set; } = "Draft"; // Draft, Approved, Paid
    public DateTime? PaidDate { get; set; }

    // ==========================================
    // 5. SNAPSHOT - Employee Info at Payroll Time (Phase 7)
    // ==========================================
    // Purpose: Eliminate runtime JOINs + Immutable audit trail
    public EmployeeSnapshot Snapshot { get; set; } = new();
  }

  /// <summary>
  /// Snapshot of employee data at the time payroll was calculated.
  /// Immutable - preserves historical accuracy even if employee data changes later.
  /// </summary>
  public class EmployeeSnapshot
  {
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string PositionTitle { get; set; } = string.Empty;
  }
}