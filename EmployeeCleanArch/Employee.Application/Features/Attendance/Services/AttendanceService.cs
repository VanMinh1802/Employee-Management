using Employee.Application.Common.Interfaces.Attendance.IService;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Features.Attendance.Dtos;
using Employee.Application.Features.Attendance.Mappers;

namespace Employee.Application.Features.Attendance.Services
{
  public class AttendanceService : IAttendanceService
  {
    private readonly IAttendanceRepository _attendanceRepo;
    private readonly IEmployeeRepository _employeeRepo;

    public AttendanceService(IAttendanceRepository attendanceRepo, IEmployeeRepository employeeRepo)
    {
      _attendanceRepo = attendanceRepo;
      _employeeRepo = employeeRepo;
    }

    public async Task<MonthlyAttendanceDto> GetMonthlyAttendanceAsync(string employeeId, string month)
    {
      var bucket = await _attendanceRepo.GetByEmployeeAndMonthAsync(employeeId, month);

      if (bucket == null)
      {
        return new MonthlyAttendanceDto
        {
          EmployeeId = employeeId,
          Month = month,
          Logs = new List<DailyLogDto>()
        };
      }

      return bucket.ToDto();
    }

    public async Task<AttendanceRangeDto> GetMyAttendanceRangeAsync(string employeeId, DateTime fromDate, DateTime toDate)
    {
      // 1. Xác định các tháng cần lấy dữ liệu
      var months = new HashSet<string>();
      var current = fromDate;
      while (current <= toDate)
      {
        months.Add(current.ToString("MM-yyyy"));
        current = current.AddMonths(1);
      }

      // 2. Fetch từ Repo
      var buckets = await _attendanceRepo.GetByMonthsAsync(months);

      // 3. Filter đúng employee và flatten logs
      var relevantBuckets = buckets.Where(b => b.EmployeeId == employeeId);
      var allLogs = new List<DailyLogDto>();

      foreach (var bucket in relevantBuckets)
      {
        var dto = bucket.ToDto();
        allLogs.AddRange(dto.Logs);
      }

      // Check Manager Role if needed
      // 4. Filter theo range ngày chính xác
      var rangeLogs = allLogs
          .Where(l => l.Date.Date >= fromDate.Date && l.Date.Date <= toDate.Date)
          .OrderBy(l => l.Date)
          .ToList();

      // 5. Tính tổng
      return new AttendanceRangeDto
      {
        EmployeeId = employeeId,
        FromDate = fromDate,
        ToDate = toDate,
        Logs = rangeLogs,
        TotalWorkingHours = rangeLogs.Sum(l => l.WorkingHours),
        TotalOvertimeHours = rangeLogs.Sum(l => l.OvertimeHours) // BUG-5 Fix: dùng OvertimeHours thay vì WorkingHours - 8
      };
    }

    public async Task<TeamAttendanceSummaryDto> GetTeamAttendanceSummaryAsync(string managerId, DateTime fromDate, DateTime toDate)
    {
      // OPT-3: Direct DB filter instead of loading all employees then filtering in-memory
      var employees = await _employeeRepo.GetByManagerIdAsync(managerId);

      // 2. Xác định tháng
      var months = new HashSet<string>();
      var current = fromDate;
      while (current <= toDate)
      {
        months.Add(current.ToString("MM-yyyy"));
        current = current.AddMonths(1);
      }

      // 3. Lấy dữ liệu chấm công
      var buckets = await _attendanceRepo.GetByMonthsAsync(months);
      var bucketMap = buckets.GroupBy(b => b.EmployeeId).ToDictionary(g => g.Key, g => g.ToList());

      var result = new TeamAttendanceSummaryDto
      {
        FromDate = fromDate,
        ToDate = toDate,
        Members = new List<TeamMemberAttendanceDto>()
      };

      foreach (var emp in employees)
      {
        var memberDto = new TeamMemberAttendanceDto
        {
          EmployeeId = emp.Id,
          EmployeeName = emp.FullName,
          Avatar = emp.AvatarUrl ?? "https://ui-avatars.com/api/?name=" + Uri.EscapeDataString(emp.FullName),
          EmployeeType = "Full Time",
          Department = emp.JobDetails?.DepartmentId ?? "N/A",
          Office = emp.PersonalInfo?.City ?? "N/A",
        };

        // Tính toán giờ làm
        if (bucketMap.TryGetValue(emp.Id, out var empBuckets))
        {
          var allLogs = empBuckets.SelectMany(b => b.ToDto().Logs)
              .Where(l => l.Date.Date >= fromDate.Date && l.Date.Date <= toDate.Date)
              .OrderBy(l => l.Date)
              .ToList();

          memberDto.TotalWorkedHours = allLogs.Sum(l => l.WorkingHours);
          memberDto.Overtime = allLogs.Sum(l => l.OvertimeHours); // BUG-5 Fix

          // Fill daily hours (cho chart/table columns) - đảm bảo đủ số ngày
          var dayCount = (toDate.Date - fromDate.Date).Days + 1;
          for (int i = 0; i < dayCount; i++)
          {
            var d = fromDate.Date.AddDays(i);
            var log = allLogs.FirstOrDefault(l => l.Date.Date == d);
            memberDto.DailyHours.Add(log?.WorkingHours ?? 0);
          }
        }
        else
        {
          // Không có dữ liệu thì fill 0
          var dayCount = (toDate.Date - fromDate.Date).Days + 1;
          memberDto.DailyHours.AddRange(Enumerable.Repeat(0.0, dayCount));
        }

        result.Members.Add(memberDto);
      }

      return result;
    }
  }
}