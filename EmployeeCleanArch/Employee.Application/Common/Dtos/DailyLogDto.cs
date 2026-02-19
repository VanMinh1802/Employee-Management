using System;

namespace Employee.Application.Common.Dtos
{
  public class DailyLogDto
  {
    public string EmployeeId { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string? Avatar { get; set; }

    public DateTime Date { get; set; }
    public DateTime? CheckIn { get; set; }
    public DateTime? CheckOut { get; set; }
    public double WorkingHours { get; set; }
    public string Status { get; set; } = "Absent";
  }
}
