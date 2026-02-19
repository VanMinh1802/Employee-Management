using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Features.Attendance.Logic;
using Employee.Domain.Entities.Attendance;
using Employee.Domain.Entities.ValueObjects;

namespace Employee.Application.Features.Attendance.Services
{
  public class AttendanceProcessingService : IAttendanceProcessingService
  {
    private readonly IRawAttendanceLogRepository _rawRepo;
    private readonly IAttendanceRepository _attendanceRepo;
    private readonly IEmployeeRepository _employeeRepo;
    private readonly IShiftRepository _shiftRepo;
    private readonly AttendanceCalculator _calculator;
    private readonly IUnitOfWork _unitOfWork;

    // Cấu hình Timezone: UTC+7
    private readonly TimeSpan _systemOffset = TimeSpan.FromHours(7);

    public AttendanceProcessingService(
        IRawAttendanceLogRepository rawRepo,
        IAttendanceRepository attendanceRepo,
        IEmployeeRepository employeeRepo,
        IShiftRepository shiftRepo,
        AttendanceCalculator calculator,
        IUnitOfWork unitOfWork)
    {
      _rawRepo = rawRepo;
      _attendanceRepo = attendanceRepo;
      _employeeRepo = employeeRepo;
      _shiftRepo = shiftRepo;
      _calculator = calculator;
      _unitOfWork = unitOfWork;
    }

    public async Task<string> ProcessRawLogsAsync()
    {
      try
      {
        // 1. CONCURRENCY: Lấy và Lock dữ liệu để tránh race condition
        var logs = await _rawRepo.GetAndLockUnprocessedLogsAsync(50);
        if (!logs.Any()) return "Found 0 unprocessed logs in DB. Please check if raw_attendance_logs collection has any record with IsProcessed: false.";

        int processedCount = 0;
        int failedCount = 0;

        // 2. Group theo ngày Local Time
        var groupedLogs = logs.GroupBy(x => new
        {
          x.EmployeeId,
          Date = (x.Timestamp + _systemOffset).Date
        });

        foreach (var group in groupedLogs)
        {
          try
          {
            await ProcessSingleGroupAsync(group.Key.EmployeeId, group.Key.Date, group.ToList());
            processedCount += group.Count();
          }
          catch (Exception ex)
          {
            failedCount += group.Count();
            await MarkGroupAsError(group, ex.Message);
          }
        }

        return $"Processed {processedCount} logs successfully. {failedCount} logs failed. Check bucket collection.";
      }
      catch (Exception ex)
      {
        return $"CRITICAL ERROR in Processing Service: {ex.Message}";
      }
    }

    private async Task ProcessSingleGroupAsync(string employeeId, DateTime workDate, List<RawAttendanceLog> newLogs)
    {
      await _unitOfWork.BeginTransactionAsync();
      try
      {
        var monthKey = workDate.ToString("MM-yyyy");

        // --- BƯỚC A: XỬ LÝ GHOST LOG ---
        await ProcessGhostLogAsync(employeeId, workDate.AddDays(-1));

        // --- BƯỚC B: CHUẨN BỊ DỮ LIỆU ---
        var shift = await GetEffectiveShiftAsync(employeeId, workDate);
        var bucket = await GetOrCreateBucketAsync(employeeId, monthKey);

        var dailyLog = bucket.DailyLogs.FirstOrDefault(x => x.Date == workDate);
        if (dailyLog == null)
        {
          dailyLog = new DailyLog
          {
            Date = workDate,
            Status = "Absent",
            ShiftCode = shift?.Code ?? "Unknown"
          };
          bucket.DailyLogs.Add(dailyLog);
        }

        // --- BƯỚC C: MERGE LOG ---
        var checkInLogs = newLogs.Where(x => x.Type == "CheckIn").Select(x => x.Timestamp).ToList();
        var checkOutLogs = newLogs.Where(x => x.Type == "CheckOut").Select(x => x.Timestamp).ToList();

        if (dailyLog.CheckIn.HasValue) checkInLogs.Add(dailyLog.CheckIn.Value);
        if (dailyLog.CheckOut.HasValue) checkOutLogs.Add(dailyLog.CheckOut.Value);

        if (checkInLogs.Any()) dailyLog.CheckIn = checkInLogs.Min();
        if (checkOutLogs.Any()) dailyLog.CheckOut = checkOutLogs.Max();

        var biometricLogs = newLogs.Where(x => x.Type != "CheckIn" && x.Type != "CheckOut").Select(x => x.Timestamp).ToList();
        if (biometricLogs.Any())
        {
          var allTimes = biometricLogs.OrderBy(x => x).ToList();
          if (!dailyLog.CheckIn.HasValue) dailyLog.CheckIn = allTimes.First();
          dailyLog.CheckOut = allTimes.Last();
        }

        // --- BƯỚC D: TÍNH TOÁN ---
        _calculator.CalculateDailyStatus(dailyLog, shift);

        // --- BƯỚC E: LƯU ---
        bucket.RecalculateTotals();
        await _attendanceRepo.UpdateAsync(bucket.Id, bucket);
        foreach (var log in newLogs) await _rawRepo.MarkAsProcessedAsync(log.Id);

        await _unitOfWork.CommitTransactionAsync();
      }
      catch (Exception)
      {
        await _unitOfWork.RollbackTransactionAsync();
        throw;
      }
    }

    private async Task ProcessGhostLogAsync(string employeeId, DateTime prevDate)
    {
      var prevMonthKey = prevDate.ToString("MM-yyyy");
      var bucket = await _attendanceRepo.GetByEmployeeAndMonthAsync(employeeId, prevMonthKey);
      if (bucket == null) return;

      var prevLog = bucket.DailyLogs.FirstOrDefault(x => x.Date == prevDate);
      if (prevLog != null && prevLog.CheckIn.HasValue && !prevLog.CheckOut.HasValue)
      {
        var prevShift = await GetEffectiveShiftAsync(employeeId, prevDate);
        if (prevShift != null)
        {
          var shiftEndDateTime = prevDate.Add(prevShift.EndTime);
          if (prevShift.IsOvernight) shiftEndDateTime = shiftEndDateTime.AddDays(1);
          prevLog.CheckOut = shiftEndDateTime - _systemOffset;
          prevLog.Status = "Missing Checkout";
          prevLog.Note += " [System Auto-closed]";
          _calculator.CalculateDailyStatus(prevLog, prevShift);
          await _attendanceRepo.UpdateAsync(bucket.Id, bucket);
        }
      }
    }

    private async Task<Shift?> GetEffectiveShiftAsync(string employeeId, DateTime date)
    {
      var rosterShift = await _shiftRepo.GetShiftByDateAsync(employeeId, date);
      if (rosterShift != null) return rosterShift;

      var employee = await _employeeRepo.GetByIdAsync(employeeId);
      if (!string.IsNullOrEmpty(employee?.JobDetails.ShiftId))
      {
        return await _shiftRepo.GetByIdAsync(employee.JobDetails.ShiftId);
      }
      return null;
    }

    private async Task<AttendanceBucket> GetOrCreateBucketAsync(string employeeId, string monthKey)
    {
      var bucket = await _attendanceRepo.GetByEmployeeAndMonthAsync(employeeId, monthKey);
      if (bucket == null)
      {
        bucket = new AttendanceBucket
        {
          EmployeeId = employeeId,
          Month = monthKey,
          DailyLogs = new List<DailyLog>()
        };
        await _attendanceRepo.CreateAsync(bucket);
        bucket = await _attendanceRepo.GetByEmployeeAndMonthAsync(employeeId, monthKey);
      }
      return bucket!;
    }

    private async Task MarkGroupAsError(IEnumerable<RawAttendanceLog> group, string error)
    {
      foreach (var log in group)
      {
        await _rawRepo.MarkAsErrorAsync(log.Id, error);
      }
    }
  }
}