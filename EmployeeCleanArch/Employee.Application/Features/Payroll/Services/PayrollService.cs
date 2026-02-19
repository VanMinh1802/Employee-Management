using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Models;
using Employee.Application.Features.Payroll.Mappers;
using Employee.Application.Features.Payroll.Dtos;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;


namespace Employee.Application.Features.Payroll.Services
{
  public class PayrollService : IPayrollService
  {
    private readonly IPayrollRepository _payrollRepo;
    public PayrollService(IPayrollRepository payrollRepo)
    {
      _payrollRepo = payrollRepo;
    }

    public async Task<PayrollDto> CalculatePayrollAsync(string employeeId, string month)
    {
      var payroll = await _payrollRepo.GetByEmployeeAndMonthAsync(employeeId, month);
      if (payroll == null)
      {
        throw new NotFoundException("Bảng lương chưa được tính cho nhân viên này. Vui lòng chạy tính lương trước.");
      }

      return payroll.ToDto();
    }

    public async Task<PayrollDto?> GetMyPayrollAsync(string employeeId, string month)
    {
      var payroll = await _payrollRepo.GetByEmployeeAndMonthAsync(employeeId, month);
      if (payroll == null) return null;

      return payroll.ToDto();
    }

    public async Task<IEnumerable<PayrollDto>> GetMyHistoryAsync(string userId)
    {
      var list = await _payrollRepo.GetByEmployeeIdAsync(userId);
      return list.Select(p => p.ToDto()).ToList();
    }

    public async Task<PayrollDto> GetByIdAsync(string id)
    {
      var payroll = await _payrollRepo.GetByIdAsync(id);
      if (payroll == null) throw new NotFoundException($"Payroll with ID {id} not found.");

      return payroll.ToDto();
    }

    public async Task<IEnumerable<PayrollDto>> GetByEmployeeIdAsync(string userId)
    {
      var list = await _payrollRepo.GetByEmployeeIdAsync(userId);
      return list.Select(p => p.ToDto()).ToList();
    }

    public async Task<IEnumerable<PayrollDto>> GetByMonthAsync(string month)
    {
      var list = await _payrollRepo.GetByMonthAsync(month);

      return list.Select(p => p.ToDto()).ToList();
    }

    public async Task<PagedResult<PayrollListDto>> GetPagedListAsync(PaginationParams pagination)
    {
      var pagedPayrolls = await _payrollRepo.GetPagedAsync(pagination);

      var dtos = pagedPayrolls.Items.Select(p => new PayrollListDto
      {
        Id = p.Id,
        EmployeeCode = p.Snapshot.EmployeeCode,
        EmployeeName = p.Snapshot.EmployeeName,
        Month = p.Month,
        GrossIncome = p.GrossIncome,
        BaseSalary = p.BaseSalary,
        Allowances = p.Allowances,
        ActualWorkingDays = p.ActualWorkingDays,
        TotalDeductions = p.TotalDeductions,
        FinalNetSalary = p.FinalNetSalary,
        Status = p.Status,
        PaidDate = p.PaidDate
      }).ToList();

      return new PagedResult<PayrollListDto>
      {
        Items = dtos,
        TotalCount = pagedPayrolls.TotalCount,
        PageNumber = pagedPayrolls.PageNumber,
        PageSize = pagedPayrolls.PageSize
      };
    }

    public async Task<PagedResult<PayrollListDto>> GetByMonthPagedAsync(string month, PaginationParams pagination)
    {
      var pagedPayrolls = await _payrollRepo.GetByMonthPagedAsync(month, pagination);

      var dtos = pagedPayrolls.Items.Select(p => new PayrollListDto
      {
        Id = p.Id,
        EmployeeCode = p.Snapshot.EmployeeCode,
        EmployeeName = p.Snapshot.EmployeeName,
        Month = p.Month,
        GrossIncome = p.GrossIncome,
        BaseSalary = p.BaseSalary,
        Allowances = p.Allowances,
        ActualWorkingDays = p.ActualWorkingDays,
        TotalDeductions = p.TotalDeductions,
        FinalNetSalary = p.FinalNetSalary,
        Status = p.Status,
        PaidDate = p.PaidDate
      }).ToList();

      return new PagedResult<PayrollListDto>
      {
        Items = dtos,
        TotalCount = pagedPayrolls.TotalCount,
        PageNumber = pagedPayrolls.PageNumber,
        PageSize = pagedPayrolls.PageSize
      };
    }
  }
}
