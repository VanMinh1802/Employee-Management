using Employee.Domain.Entities.Common;
using System;

namespace Employee.Domain.Entities.Leave
{
    public class LeaveType : BaseEntity
    {
        public string Name { get; set; } = string.Empty; // e.g., Annual Leave, Sick Leave
        public string Code { get; set; } = string.Empty; // AL, SL
        
        public string Description { get; set; } = string.Empty;

        // Số ngày mặc định được cấp mỗi năm
        public int DefaultDaysPerYear { get; set; } = 12;

        // Có được cộng dồn theo tháng không? (Accrual)
        public bool IsAccrual { get; set; } = true; 

        // Tỉ lệ cộng dồn mỗi tháng (ví dụ 1.0 hoặc 1.25)
        public double AccrualRatePerMonth { get; set; } = 1.0;

        // Có cho phép chuyển sang năm sau không?
        public bool AllowCarryForward { get; set; } = false;
        
        // Số ngày tối đa được chuyển sang năm sau
        public int MaxCarryForwardDays { get; set; } = 0;

        // Có áp dụng luật Sandwich không? (Nếu nghỉ T6, T2 -> Mất cả T7, CN)
        public bool IsSandwichRuleApplied { get; set; } = false;

        public int DefaultDays { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
