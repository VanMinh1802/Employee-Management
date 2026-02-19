using Employee.Domain.Entities.Common;
using Employee.Domain.Entities.ValueObjects;

namespace Employee.Domain.Entities.Attendance
{
  public class AttendanceBucket : BaseEntity
  {
    public string EmployeeId { get; set; } = string.Empty;

    // Khóa định danh tháng: "01-2026", "02-2026"...
    public string Month { get; set; } = string.Empty;

    // Danh sách các ngày công trong tháng đó
    public List<DailyLog> DailyLogs { get; set; } = new();

    // Tổng kết nhanh (Optional)
    public int TotalPresent { get; set; }
    public int TotalLate { get; set; }
    public double TotalOvertime { get; set; }

    public void RecalculateTotals()
    {
      TotalPresent = DailyLogs.Count(x => x.Status != "Absent" && !string.IsNullOrEmpty(x.Status));
      TotalLate = DailyLogs.Count(x => x.Status == "Late");
      TotalOvertime = DailyLogs.Sum(x => x.OvertimeHours);
    }
  }
}