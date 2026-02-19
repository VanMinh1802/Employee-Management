using Employee.Domain.Entities.Attendance;
using Employee.Domain.Entities.ValueObjects;

namespace Employee.Application.Features.Attendance.Logic
{
  public class AttendanceCalculator
  {
    private readonly TimeSpan _systemOffset;

    // Có thể Inject cấu hình Timezone vào đây
    public AttendanceCalculator(TimeSpan systemOffset)
    {
      _systemOffset = systemOffset;
    }

    /// <summary>
    /// Hàm thuần túy tính toán: Input là Log + Shift -> Output là update trạng thái Log
    /// </summary>
    public void CalculateDailyStatus(DailyLog log, Shift? shift)
    {
      // 1. Nếu không có ca hoặc chưa check-in
      if (shift == null || !log.CheckIn.HasValue)
      {
        log.Status = log.CheckIn.HasValue ? "Present (No Shift)" : "Absent";
        log.WorkingHours = 0;
        log.LateMinutes = 0;
        log.EarlyLeaveMinutes = 0;
        return;
      }

      // 2. Chuẩn bị Time (UTC -> Local)
      var localCheckIn = log.CheckIn.Value + _systemOffset;
      var localCheckOut = log.CheckOut.HasValue ? (log.CheckOut.Value + _systemOffset) : (DateTime?)null;

      // 3. Xây dựng khung giờ chuẩn của Ca
      var shiftStart = log.Date.Add(shift.StartTime);
      var shiftEnd = log.Date.Add(shift.EndTime);
      if (shift.IsOvernight) shiftEnd = shiftEnd.AddDays(1);

      // 4. Tính LATE
      var lateThreshold = shiftStart.AddMinutes(shift.GracePeriodMinutes);
      if (localCheckIn > lateThreshold)
      {
        log.Status = "Late";
        log.LateMinutes = (int)(localCheckIn - shiftStart).TotalMinutes;
      }
      else
      {
        log.Status = "Present";
        log.LateMinutes = 0;
      }

      // 5. Tính EARLY & WORKING HOURS
      if (localCheckOut.HasValue)
      {
        // Về sớm?
        if (localCheckOut.Value < shiftEnd)
        {
          log.EarlyLeaveMinutes = (int)(shiftEnd - localCheckOut.Value).TotalMinutes;
          if (log.Status != "Late") log.Status = "Early Leave";
          log.OvertimeHours = 0;
        }
        else
        {
          log.EarlyLeaveMinutes = 0;
          // Tính OT: Nếu về trễ hơn ShiftEnd ít nhất 15 phút thì bắt đầu tính OT
          var otMinutes = (localCheckOut.Value - shiftEnd).TotalMinutes;
          log.OvertimeHours = otMinutes >= 15 ? Math.Round(otMinutes / 60.0, 2) : 0;
        }

        // Tính Working Hours
        var duration = (localCheckOut.Value - localCheckIn).TotalHours;

        // Trừ giờ nghỉ (Logic Overlap)
        var breakStart = log.Date.Add(shift.BreakStartTime);
        var breakEnd = log.Date.Add(shift.BreakEndTime);
        if (shift.BreakEndTime < shift.BreakStartTime) breakEnd = breakEnd.AddDays(1);

        // Tìm khoảng thời gian giao nhau giữa [CheckIn-CheckOut] và [BreakStart-BreakEnd]
        var overlapStart = localCheckIn > breakStart ? localCheckIn : breakStart;
        var overlapEnd = localCheckOut.Value < breakEnd ? localCheckOut.Value : breakEnd;

        double breakDeduct = 0;
        if (overlapStart < overlapEnd)
        {
          breakDeduct = (overlapEnd - overlapStart).TotalHours;
        }

        log.WorkingHours = Math.Max(0, duration - breakDeduct);
      }
      else
      {
        log.WorkingHours = 0;
      }

      // 6. Set Metadata
      log.IsWeekend = (log.Date.DayOfWeek == DayOfWeek.Saturday || log.Date.DayOfWeek == DayOfWeek.Sunday);
    }
  }
}