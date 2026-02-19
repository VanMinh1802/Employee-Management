using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Domain.Entities.Payroll;

using Employee.Application.Common.Models;

namespace Employee.Application.Features.Payroll.Services
{
  public class PayrollProcessingService : IPayrollProcessingService
  {
    private readonly IPayrollRepository _payrollRepo;
    private readonly IEmployeeRepository _employeeRepo;
    private readonly IContractRepository _contractRepo;
    private readonly IAttendanceRepository _attendanceRepo;
    private readonly ILeaveAllocationRepository _leaveRepo;
    private readonly IDepartmentRepository _deptRepo;
    private readonly IPositionRepository _positionRepo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISystemSettingService _settingService;

    public PayrollProcessingService(
        IPayrollRepository payrollRepo,
        IEmployeeRepository employeeRepo,
        IContractRepository contractRepo,
        IAttendanceRepository attendanceRepo,
        ILeaveAllocationRepository leaveRepo,
        IDepartmentRepository deptRepo,
        IPositionRepository positionRepo,
        IUnitOfWork unitOfWork,
        ISystemSettingService settingService)
    {
      _payrollRepo = payrollRepo;
      _employeeRepo = employeeRepo;
      _contractRepo = contractRepo;
      _attendanceRepo = attendanceRepo;
      _leaveRepo = leaveRepo;
      _deptRepo = deptRepo;
      _positionRepo = positionRepo;
      _unitOfWork = unitOfWork;
      _settingService = settingService;
    }

    public async Task<int> CalculatePayrollAsync(string month, string year)
    {
      int count = 0;
      var monthKey = $"{month}-{year}";
      // Calculate Previous Month Key (Handling Year rollover)
      var currentMonthDate = new DateTime(int.Parse(year), int.Parse(month), 1);
      var prevMonthDate = currentMonthDate.AddMonths(-1);
      var prevMonthKey = $"{prevMonthDate.Month:D2}-{prevMonthDate.Year}";

      await _unitOfWork.BeginTransactionAsync();
      try
      {
        // 1. Data Fetching
        // OPT-1: Fetch all settings in 1 batch query instead of 8 sequential calls
        var settingKeys = new[] { "BHXH_RATE", "BHYT_RATE", "BHTN_RATE", "INSURANCE_SALARY_CAP",
            "PERSONAL_DEDUCTION", "DEPENDENT_DEDUCTION", "STANDARD_WORKING_DAYS", "OT_RATE_NORMAL" };
        var settings = await _settingService.GetMultipleAsync(settingKeys);

        decimal ParseSetting(string key, decimal fallback) =>
            settings.TryGetValue(key, out var val) && decimal.TryParse(val, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var r) ? r : fallback;

        decimal bhxhRate = ParseSetting("BHXH_RATE", 0.08m);
        decimal bhytRate = ParseSetting("BHYT_RATE", 0.015m);
        decimal bhtnRate = ParseSetting("BHTN_RATE", 0.01m);
        decimal insuranceCap = ParseSetting("INSURANCE_SALARY_CAP", 36000000m);
        decimal personalDeduction = ParseSetting("PERSONAL_DEDUCTION", 11000000m);
        decimal dependentDeduction = ParseSetting("DEPENDENT_DEDUCTION", 4400000m);
        double standardWorkDays = (double)ParseSetting("STANDARD_WORKING_DAYS", 26m);
        decimal otRateNormal = ParseSetting("OT_RATE_NORMAL", 1.5m);

        var employeesPaged = await _employeeRepo.GetPagedAsync(new PaginationParams { PageNumber = 1, PageSize = 1000 });
        var employees = employeesPaged.Items;
        var employeeMap = employees.ToDictionary(e => e.Id);
        var salaryInfos = await _contractRepo.GetActiveSalaryInfoAsync();
        var salaryMap = salaryInfos.ToDictionary(s => s.EmployeeId);

        // ... (Snapshot names fetching omitted for brevity, assume same) ...
        // Re-fetch names logic here if needed or keep using existing variables

        var deptIds = employees.Select(e => e.JobDetails?.DepartmentId).Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
        var positionIds = employees.Select(e => e.JobDetails?.PositionId).Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
        var deptNames = await _deptRepo.GetNamesByIdsAsync(deptIds!);
        var positionNames = await _positionRepo.GetNamesByIdsAsync(positionIds!);

        var attendanceBuckets = await _attendanceRepo.GetByMonthAsync(monthKey);
        var attendanceMap = attendanceBuckets.ToDictionary(b => b.EmployeeId);

        // OPT-2: Prefetch all payrolls for current + previous month (1 batch query instead of 2N)
        var allPayrolls = await _payrollRepo.GetByMonthsAsync(new[] { monthKey, prevMonthKey });
        var prevPayrollMap = allPayrolls.Where(p => p.Month == prevMonthKey).ToDictionary(p => p.EmployeeId);
        var currentPayrollMap = allPayrolls.Where(p => p.Month == monthKey).ToDictionary(p => p.EmployeeId);

        foreach (var employeeId in employeeMap.Keys)
        {
          if (!salaryMap.TryGetValue(employeeId, out var salaryInfo)) continue;

          var emp = employeeMap[employeeId];
          var bucket = attendanceMap.ContainsKey(employeeId) ? attendanceMap[employeeId] : null;

          // 1. Calculate Days
          int daysInMonth = DateTime.DaysInMonth(int.Parse(year), int.Parse(month));
          double presentDays = bucket?.TotalPresent ?? 0;
          double actualPayableDays = presentDays;

          // 2. Gross
          decimal baseSalary = salaryInfo.BasicSalary;
          decimal allowances = salaryInfo.TransportAllowance + salaryInfo.LunchAllowance;

          // Tính lương OT (Sử dụng hệ số động)
          decimal overtimeHours = (decimal)(bucket?.TotalOvertime ?? 0);
          decimal hourlyRate = baseSalary / (decimal)standardWorkDays / 8;
          decimal overtimePay = overtimeHours * hourlyRate * otRateNormal;

          decimal grossIncome = ((baseSalary + allowances) / (decimal)standardWorkDays * (decimal)actualPayableDays) + overtimePay;

          // 3. Insurance (BUG-1 Fix: tính trên baseSalary, không phải grossIncome)
          decimal insuranceSalary = Math.Min(baseSalary, insuranceCap);
          decimal bhxh = insuranceSalary * bhxhRate;
          decimal bhyt = insuranceSalary * bhytRate;
          decimal bhtn = insuranceSalary * bhtnRate;

          // 4. Tax
          decimal incomeBeforeTax = grossIncome - (bhxh + bhyt + bhtn);
          decimal personalDeductionTotal = personalDeduction + (emp.PersonalInfo.DependentCount * dependentDeduction);
          decimal taxableIncome = incomeBeforeTax - personalDeductionTotal;
          if (taxableIncome < 0) taxableIncome = 0;
          decimal tax = CalculatePersonalIncomeTax(taxableIncome);

          // 5. DEBT LOGIC (Phase 11)
          decimal debtPaid = 0;

          // OPT-2: Use prefetched previous month payroll instead of N+1 query
          if (prevPayrollMap.TryGetValue(employeeId, out var prevPayroll) && prevPayroll.DebtAmount > 0)
          {
            debtPaid = prevPayroll.DebtAmount; // Try to pay all debt
          }

          // 6. Net Calculation
          decimal netSalary = grossIncome - (bhxh + bhyt + bhtn + tax) - debtPaid;
          decimal newDebt = 0;

          if (netSalary < 0)
          {
            newDebt = Math.Abs(netSalary);
            netSalary = 0;
          }

          // 7. Save (OPT-2: Use prefetched current month payroll)
          var payroll = currentPayrollMap.TryGetValue(employeeId, out var existingPayroll)
              ? existingPayroll
              : new PayrollEntity { EmployeeId = employeeId, Month = monthKey };

          payroll.BaseSalary = baseSalary;
          payroll.Allowances = allowances;
          payroll.TotalWorkingDays = standardWorkDays;
          payroll.ActualWorkingDays = presentDays;
          payroll.PayableDays = actualPayableDays;
          payroll.OvertimeHours = (double)overtimeHours;
          payroll.OvertimePay = overtimePay;
          payroll.GrossIncome = grossIncome;
          payroll.SocialInsurance = bhxh;
          payroll.HealthInsurance = bhyt;
          payroll.UnemploymentInsurance = bhtn;
          payroll.PersonalIncomeTax = tax;

          // New Fields
          payroll.DebtPaid = debtPaid;
          payroll.DebtAmount = newDebt;
          payroll.FinalNetSalary = netSalary; // Now 0 if negative
          payroll.TotalDeductions = bhxh + bhyt + bhtn + tax + debtPaid; // BUG-2 Fix: gán TotalDeductions

          payroll.Snapshot = new EmployeeSnapshot
          {
            EmployeeName = emp.FullName,
            EmployeeCode = emp.EmployeeCode,
            DepartmentName = emp.JobDetails?.DepartmentId != null && deptNames.TryGetValue(emp.JobDetails.DepartmentId, out var deptName) ? deptName : "Unknown",
            PositionTitle = emp.JobDetails?.PositionId != null && positionNames.TryGetValue(emp.JobDetails.PositionId, out var posName) ? posName : "Unknown"
          };

          if (payroll.Status != "Finalized")
          {
            if (string.IsNullOrEmpty(payroll.Id))
              await _payrollRepo.CreateAsync(payroll);
            else
              await _payrollRepo.UpdateAsync(payroll.Id, payroll);
          }
          count++;
        }

        await _unitOfWork.CommitTransactionAsync();
        return count;
      }
      catch (Exception)
      {
        await _unitOfWork.RollbackTransactionAsync();
        throw;
      }
    }

    public async Task FinalizePayrollAsync(string month, string year)
    {
      var monthKey = $"{month}-{year}";
      var payrolls = await _payrollRepo.GetByMonthAsync(monthKey);
      foreach (var p in payrolls)
      {
        p.Status = "Finalized";
        await _payrollRepo.UpdateAsync(p.Id, p);
      }
    }

    private decimal CalculatePersonalIncomeTax(decimal taxableIncome)
    {
      if (taxableIncome <= 0) return 0;

      // Biểu thuế lũy tiến từng phần theo quy định Việt Nam (7 Bậc)
      // 1. Đến 5tr: 5%
      if (taxableIncome <= 5000000)
        return taxableIncome * 0.05m;

      // 2. Trên 5tr đến 10tr: 10% trừ 0.25tr
      if (taxableIncome <= 10000000)
        return taxableIncome * 0.10m - 250000;

      // 3. Trên 10tr đến 18tr: 15% trừ 0.75tr
      if (taxableIncome <= 18000000)
        return taxableIncome * 0.15m - 750000;

      // 4. Trên 18tr đến 32tr: 20% trừ 1.65tr
      if (taxableIncome <= 32000000)
        return taxableIncome * 0.20m - 1650000;

      // 5. Trên 32tr đến 52tr: 25% trừ 3.25tr
      if (taxableIncome <= 52000000)
        return taxableIncome * 0.25m - 3250000;

      // 6. Trên 52tr đến 80tr: 30% trừ 5.85tr
      if (taxableIncome <= 80000000)
        return taxableIncome * 0.30m - 5850000;

      // 7. Trên 80tr: 35% trừ 9.85tr
      return taxableIncome * 0.35m - 9850000;
    }
  }
}
