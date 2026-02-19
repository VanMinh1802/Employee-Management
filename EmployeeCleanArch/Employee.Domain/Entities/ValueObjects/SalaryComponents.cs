namespace Employee.Domain.Entities.ValueObjects
{
    public class SalaryComponents
    {
        public decimal BasicSalary { get; set; } // Lương cơ bản (bắt buộc)
        public decimal TransportAllowance { get; set; } // Phụ cấp đi lại
        public decimal LunchAllowance { get; set; }     // Phụ cấp ăn trưa
        public decimal OtherAllowance { get; set; }     // Phụ cấp khác
    }
}