using Employee.Domain.Entities.Common;
using System;

namespace Employee.Domain.Entities.Leave
{
  public class LeaveAllocation : BaseEntity
  {
    public string EmployeeId { get; set; } = string.Empty;
    public string LeaveTypeId { get; set; } = string.Empty; // FK to LeaveType
    public string Year { get; set; } = DateTime.UtcNow.Year.ToString(); // Quản lý theo năm: "2026"

    // Số ngày được cấp đầu kỳ (hoặc mang từ năm ngoái sang)
    public double NumberOfDays { get; set; }

    // Số ngày đã cộng dồn thêm trong năm (nếu là Accrual)
    public double AccruedDays { get; set; }

    // Số ngày đã sử dụng
    public double UsedDays { get; set; }

    // Đánh dấu tháng cuối cùng được cộng phép tự động (VD: "2026-02")
    // Dùng để tránh cộng trùng lặp trong cùng 1 tháng.
    public string? LastAccrualMonth { get; set; }

    // Số dư hiện tại = (NumberOfDays + AccruedDays) - UsedDays
    public double CurrentBalance => NumberOfDays + AccruedDays - UsedDays;
  }
}
