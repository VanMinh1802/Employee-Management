using Employee.Application.Common.Models;
using Employee.Domain.Entities.Payroll;
using System.Collections.Generic;

namespace Employee.Application.Common.Interfaces.Organization.IRepository
{
  public interface IPayrollRepository
  {
    Task<PayrollEntity?> GetByIdAsync(string id);
    Task<List<PayrollEntity>> GetByMonthAsync(string month);
    Task<List<PayrollEntity>> GetByMonthsAsync(IEnumerable<string> months); // OPT-2
    Task<PayrollEntity?> GetByEmployeeAndMonthAsync(string employeeId, string month);
    Task<List<PayrollEntity>> GetByEmployeeIdAsync(string employeeId);
    Task CreateAsync(PayrollEntity payroll);
    Task UpdateAsync(string id, PayrollEntity payroll);

    // New: Pagination support
    Task<PagedResult<PayrollEntity>> GetPagedAsync(PaginationParams pagination);
    Task<PagedResult<PayrollEntity>> GetByMonthPagedAsync(string month, PaginationParams pagination);

    // New: Transaction Support (Phase 11)
    Task ClearAllAsync();
    Task DeleteByEmployeeIdAsync(string employeeId); // IMP-3
  }
}