using Employee.Domain.Entities.Common;
using Employee.Domain.Entities.ValueObjects;

namespace Employee.Domain.Entities.HumanResource
{
    public class EmployeeEntity : BaseEntity
    {
        public string EmployeeCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; } // Thêm cái này để lưu ảnh

        // 1. Nhúng Personal Info
        public PersonalInfo PersonalInfo { get; set; } = new();

        // 2. Nhúng Job Details (Chứa các khóa ngoại)
        public JobDetails JobDetails { get; set; } = new();

        // 3. Nhúng Bank Details
        public BankDetails BankDetails { get; set; } = new();
    }
}