namespace Employee.Domain.Entities.ValueObjects
{
  public class DailyLog
  {
    public DateTime Date { get; set; } // Ngày làm việc

    // Giờ thực tế từ RawLog
    public DateTime? CheckIn { get; set; }
    public DateTime? CheckOut { get; set; }

    public string ShiftCode { get; set; } = string.Empty; // Ca làm việc hôm đó

    // Kết quả tính toán
    public double WorkingHours { get; set; }
    public int LateMinutes { get; set; } // Số phút đi trễ
    public int EarlyLeaveMinutes { get; set; } // Số phút về sớm
    public double OvertimeHours { get; set; } // Số giờ làm thêm

    // Trạng thái: "Present", "Absent", "Leave" (Nghỉ phép), "Holiday"
    public string Status { get; set; } = "Absent";

    public string Note { get; set; } = string.Empty;

    public bool IsHoliday { get; set; }
    public bool IsWeekend { get; set; }
  }
}