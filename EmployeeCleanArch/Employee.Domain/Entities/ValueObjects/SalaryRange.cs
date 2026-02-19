namespace Employee.Domain.Entities.ValueObjects
{
    public class SalaryRange
    {
        public decimal Min { get; set; }
        public decimal Max { get; set; }
        public string Currency { get; set; } = "VND";
    }
}