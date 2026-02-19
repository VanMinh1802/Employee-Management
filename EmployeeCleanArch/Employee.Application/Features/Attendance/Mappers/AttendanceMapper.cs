using Employee.Application.Features.Attendance.Dtos;
using Employee.Domain.Entities.Attendance;
using Employee.Domain.Entities.ValueObjects; // Import namespace chứa DailyLog

namespace Employee.Application.Features.Attendance.Mappers
{
  public static class AttendanceMapper
  {
    // 1. RawLog Mapper (Dùng khi Check-in)
    public static RawAttendanceLog ToRawEntity(this CheckInRequestDto dto, string employeeId)
    {
      return new RawAttendanceLog
      {
        EmployeeId = employeeId,
        Timestamp = DateTime.UtcNow, // Luôn lấy giờ Server
        Type = dto.Type,
        DeviceId = dto.DeviceId,
        IsProcessed = false, // Mặc định chưa xử lý
        ProcessingError = null
      };
    }

    // 2. Bucket Mapper (Dùng khi xem bảng công tháng)
    public static MonthlyAttendanceDto ToDto(this AttendanceBucket entity)
    {
      // Tính tổng giờ làm của cả tháng
      double totalHours = entity.DailyLogs.Sum(x => x.WorkingHours);

      return new MonthlyAttendanceDto
      {
        EmployeeId = entity.EmployeeId,
        Month = entity.Month,
        TotalPresent = entity.TotalPresent,
        TotalLate = entity.TotalLate,
        TotalWorkingHours = Math.Round(totalHours, 2),

        // Map danh sách ngày công
        Logs = entity.DailyLogs.Select(log => log.ToDto()).OrderBy(x => x.Date).ToList()
      };
    }

    // 3. DailyLog Mapper (Helper function)
    // Chuyển từ ValueObject DailyLog (trong JSON DB) ra DTO
    public static DailyLogDto ToDto(this DailyLog log)
    {
      return new DailyLogDto
      {
        Date = log.Date,
        DayOfWeek = log.Date.DayOfWeek.ToString(), // Mon, Tue...
        CheckInTime = log.CheckIn,
        CheckOutTime = log.CheckOut,
        ShiftCode = log.ShiftCode,
        WorkingHours = Math.Round(log.WorkingHours, 2),
        LateMinutes = log.LateMinutes,
        EarlyLeaveMinutes = log.EarlyLeaveMinutes,
        Status = log.Status,
        OvertimeHours = Math.Round(log.OvertimeHours, 2), // BUG-5 Fix: map OT hours
        IsWeekend = log.IsWeekend,
        IsHoliday = log.IsHoliday
      };
    }
  }
}