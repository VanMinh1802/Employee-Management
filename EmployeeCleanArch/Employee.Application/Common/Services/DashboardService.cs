using Employee.Application.Common.Dtos;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using System.Globalization;

using Employee.Application.Common.Models;
using Employee.Domain.Entities.HumanResource;

namespace Employee.Application.Common.Services
{
  public class DashboardService : IDashboardService
  {
    private readonly IEmployeeRepository _employeeRepo;
    private readonly ILeaveRequestRepository _leaveRepo;
    private readonly IPayrollRepository _payrollRepo;
    private readonly IAttendanceRepository _attendanceRepo;
    private readonly IJobVacancyRepository _jobRepo;
    private readonly ICandidateRepository _candidateRepo;
    private readonly IInterviewRepository _interviewRepo;
    private readonly IPositionRepository _positionRepo;

    public DashboardService(
        IEmployeeRepository employeeRepo,
        ILeaveRequestRepository leaveRepo,
        IPayrollRepository payrollRepo,
        IAttendanceRepository attendanceRepo,
        IJobVacancyRepository jobRepo,
        ICandidateRepository candidateRepo,
        IInterviewRepository interviewRepo,
        IPositionRepository positionRepo)
    {
      _employeeRepo = employeeRepo;
      _leaveRepo = leaveRepo;
      _payrollRepo = payrollRepo;
      _attendanceRepo = attendanceRepo;
      _jobRepo = jobRepo;
      _candidateRepo = candidateRepo;
      _interviewRepo = interviewRepo;
      _positionRepo = positionRepo;
    }

    public async Task<DashboardDto> GetDashboardDataAsync()
    {
      var dto = new DashboardDto();

      // 1. Total Employees
      // Use GetPagedAsync with PageSize=1000 to get all (temporary fix for removed GetAllAsync)
      var employeesPaged = await _employeeRepo.GetPagedAsync(new PaginationParams { PageNumber = 1, PageSize = 1000 });
      var employees = employeesPaged.Items;
      var totalEmployees = employeesPaged.TotalCount;

      // 2. New Hires (Joined this month)
      var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
      var newHires = employees.Count(e => e.JobDetails != null && e.JobDetails.JoinDate >= startOfMonth);

      // 3. Pending Leaves
      // Use GetPagedAsync with PageSize=1000
      var leavesPaged = await _leaveRepo.GetPagedAsync(new PaginationParams { PageNumber = 1, PageSize = 1000 });
      var leaves = leavesPaged.Items;
      var pendingLeaves = leaves.Count(l => l.Status == "Pending");

      // 4. Payroll Cost (This month)
      var currentMonthStr = DateTime.UtcNow.ToString("MM-yyyy");
      var payrolls = await _payrollRepo.GetByMonthAsync(currentMonthStr);
      var totalPayrollCost = payrolls.Sum(p => p.FinalNetSalary);

      // Populate Cards
      dto.SummaryCards.Add(new SummaryCardDto
      {
        Title = "Total Employees",
        Value = totalEmployees.ToString(),
        Icon = "👥",
        ColorScheme = "blue"
      });

      dto.SummaryCards.Add(new SummaryCardDto
      {
        Title = "New Hires",
        Value = newHires.ToString(),
        Icon = "🎯",
        ColorScheme = "green"
      });

      dto.SummaryCards.Add(new SummaryCardDto
      {
        Title = "Pending Leaves",
        Value = pendingLeaves.ToString(),
        Icon = "📝",
        ColorScheme = "orange"
      });

      dto.SummaryCards.Add(new SummaryCardDto
      {
        Title = "Total Payroll Cost",
        Value = totalPayrollCost > 0 ? $"${totalPayrollCost / 1000m:F1}k" : "$0",
        Icon = "💰",
        ColorScheme = "purple"
      });

      // 5. Attendance Trends (Last 7 days presence)
      // Simplified: Just Get this month bucket and count presence per day?
      // Or just mock trend for now as calculating valid trends from bucket is complex logic.
      // Let's implement basic logic: Count present status for last 7 days.

      var trendLabels = new List<string>();
      var trendData = new List<int>();

      // Get buckets for this month
      var buckets = await _attendanceRepo.GetByMonthAsync(currentMonthStr);
      var allLogs = buckets.SelectMany(b => b.DailyLogs).ToList();

      // Last 7 days
      for (int i = 6; i >= 0; i--)
      {
        var day = DateTime.UtcNow.Date.AddDays(-i);
        var label = day.ToString("dd/MM");
        var count = allLogs.Count(l => l.Date.Date == day && l.Status == "Present");

        trendLabels.Add(label);
        trendData.Add(count);
      }

      dto.AttendanceTrend = new AttendanceTrendDto
      {
        Labels = trendLabels,
        Data = trendData
      };

      // 6. Recruitment Stats (Dynamic)
      var candidates = await _candidateRepo.GetAllAsync();
      var vacancies = await _jobRepo.GetAllAsync();
      var interviews = await _interviewRepo.GetAllAsync();

      dto.RecruitmentStats = new RecruitmentStatsDto
      {
        JobOpenings = vacancies.Count(v => v.Status == "Open"),
        NewCandidates = candidates.Count(c => c.AppliedDate >= startOfMonth),
        Interviewed = interviews.Count(i => i.Status == "Completed"),
        PendingFeedback = interviews.Count(i => i.Status == "Completed" && string.IsNullOrEmpty(i.Feedback))
      };

      // 7. Recent Jobs (Dynamic)
      dto.RecentJobs = vacancies.OrderByDescending(v => v.CreatedAt).Take(5).Select(v => new JobVacancyDto
      {
        Title = v.Title,
        Vacancies = v.Vacancies,
        TotalCandidates = candidates.Count(c => c.JobVacancyId == v.Id),
        ExpiredDate = v.ExpiredDate
      }).ToList();

      // 8. Ongoing Processes (Dynamic)
      dto.OngoingProcesses = candidates.Where(c => c.Status != "Rejected" && c.Status != "Hired").Take(5).Select(c => new OngoingProcessDto
      {
        CandidateName = c.FullName,
        Role = vacancies.FirstOrDefault(v => v.Id == c.JobVacancyId)?.Title ?? "Unknown",
        Status = c.Status
      }).ToList();

      // 9. Who's On Leave (Dynamic)
      var activeLeaves = leaves.Where(l => l.Status == "Approved" && l.FromDate <= DateTime.UtcNow && l.ToDate >= DateTime.UtcNow).ToList();
      dto.WhoIsOnLeave = activeLeaves.Select(l =>
      {
        var emp = employees.FirstOrDefault(e => e.Id == l.EmployeeId);
        return new DashboardLeaveDto
        {
          EmployeeName = emp?.FullName ?? "Unknown",
          AvatarUrl = emp?.AvatarUrl ?? string.Empty,
          Status = "On Leave"
        };
      }).Take(5).ToList();

      // 10. Upcoming Events (Dynamic: Birthdays, Anniversaries)
      var next30Days = DateTime.UtcNow.Date.AddDays(30);
      var events = new List<DashboardEventDto>();

      foreach (var emp in employees)
      {
        // 10.1 Birthday
        var bday = new DateTime(DateTime.UtcNow.Year, emp.PersonalInfo.Dob.Month, emp.PersonalInfo.Dob.Day);
        if (bday < DateTime.UtcNow.Date) bday = bday.AddYears(1);
        if (bday <= next30Days)
        {
          events.Add(new DashboardEventDto { Title = $"Birthday: {emp.FullName}", Date = bday, Type = "Birthday" });
        }

        // 10.2 Join Anniversary
        if (emp.JobDetails != null)
        {
          var anniv = new DateTime(DateTime.UtcNow.Year, emp.JobDetails.JoinDate.Month, emp.JobDetails.JoinDate.Day);
          if (anniv < DateTime.UtcNow.Date) anniv = anniv.AddYears(1);
          var years = DateTime.UtcNow.Year - emp.JobDetails.JoinDate.Year;
          if (years > 0 && anniv <= next30Days)
          {
            events.Add(new DashboardEventDto { Title = $"{years}Y Anniversary: {emp.FullName}", Date = anniv, Type = "Anniversary" });
          }
        }
      }
      dto.UpcomingEvents = events.OrderBy(e => e.Date).Take(10).ToList();

      // 11. Today Interviews (Dynamic)
      var todayInterviews = await _interviewRepo.GetByDateAsync(DateTime.UtcNow);
      dto.TodayInterviews = todayInterviews.Select(i =>
      {
        var candidate = candidates.FirstOrDefault(c => c.Id == i.CandidateId);
        return new InterviewDto
        {
          CandidateName = candidate?.FullName ?? "Unknown",
          Time = i.ScheduledTime.ToString("hh:mm tt"),
          Duration = $"{i.DurationMinutes} min"
        };
      }).ToList();

      // 12. Recent Hires (Last 30 days)
      var recentHireEmployees = employees
        .Where(e => e.JobDetails != null && e.JobDetails.JoinDate >= DateTime.UtcNow.AddDays(-30))
        .OrderByDescending(e => e.JobDetails!.JoinDate)
        .Take(5)
        .ToList();

      var positionIds = recentHireEmployees.Select(e => e.JobDetails.PositionId).Distinct().ToList();
      var positions = await _positionRepo.GetNamesByIdsAsync(positionIds);

      dto.RecentHires = recentHireEmployees.Select(e => new NewHireDto
      {
        Name = e.FullName,
        Initials = GetInitials(e.FullName),
        Position = positions.ContainsKey(e.JobDetails.PositionId) ? positions[e.JobDetails.PositionId] : "Unknown",
        JoinDate = e.JobDetails.JoinDate,
        ColorScheme = GetRandomColor(e.Id.GetHashCode())
      }).ToList();

      // 13. Pending Requests (Leaves) (Limit 5)
      // Fix: Use CreatedAt instead of SubmitDate
      var pendingLeaveRequests = leaves
        .Where(l => l.Status == "Pending")
        .OrderByDescending(l => l.CreatedAt)
        .Take(5)
        .Select(l =>
        {
          var emp = employees.FirstOrDefault(e => e.Id == l.EmployeeId);
          return new PendingRequestDto
          {
            EmployeeName = emp?.FullName ?? "Unknown",
            Initials = GetInitials(emp?.FullName ?? "U"),
            DateRange = $"{l.FromDate:MMM dd} - {l.ToDate:MMM dd}",
            Type = "Annual Leave", // Simplified
            ColorScheme = GetRandomColor(l.Id.GetHashCode())
          };
        }).ToList();

      dto.PendingRequests = pendingLeaveRequests;

      return dto;
    }

    private string GetInitials(string name)
    {
      if (string.IsNullOrWhiteSpace(name)) return "";
      var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
      if (parts.Length == 0) return "";
      if (parts.Length == 1) return parts[0].Length > 1 ? parts[0].Substring(0, 2).ToUpper() : parts[0].ToUpper();
      return (parts[0][0].ToString() + parts[parts.Length - 1][0].ToString()).ToUpper();
    }

    private string GetRandomColor(int seed)
    {
      var colors = new[] { "blue", "green", "purple", "orange", "pink", "teal" };
      return colors[Math.Abs(seed) % colors.Length];
    }
  }
}
