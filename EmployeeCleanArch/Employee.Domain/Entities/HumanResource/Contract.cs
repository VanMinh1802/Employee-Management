using Employee.Domain.Entities.Common;
using Employee.Domain.Entities.ValueObjects;

namespace Employee.Domain.Entities.HumanResource
{
    public class ContractEntity : BaseEntity
    {
        public string EmployeeId { get; set; } = string.Empty; // FK

        public string ContractCode { get; set; } = string.Empty; // Mã HĐ (HĐ-2024-001)
        public string Type { get; set; } = "Fixed-Term"; // Fixed-Term (Có thời hạn), Indefinite (Vô thời hạn)

        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; } // Null nếu là vô thời hạn

        // Nhúng chi tiết lương
        public SalaryComponents Salary { get; set; } = new();

        public string Status { get; set; } = "Active"; // Active, Expired, Terminated
        public string? Note { get; set; }
        public string? FileUrl { get; set; } // Link file PDF hợp đồng (làm sau)
    }
}