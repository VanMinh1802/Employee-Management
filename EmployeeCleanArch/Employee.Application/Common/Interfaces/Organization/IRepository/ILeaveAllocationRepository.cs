using Employee.Domain.Entities.Leave;
using Employee.Application.Common.Models; // Add using

namespace Employee.Application.Common.Interfaces.Organization.IRepository
{
  public interface ILeaveAllocationRepository
  {
    Task<LeaveAllocation?> GetByEmployeeAndTypeAsync(string employeeId, string leaveTypeId, string year);
    Task<IEnumerable<LeaveAllocation>> GetByEmployeeAsync(string employeeId, string year);
    Task<IEnumerable<LeaveAllocation>> GetByEmployeeIdAsync(string employeeId);
    Task<PagedResult<LeaveAllocation>> GetPagedAsync(PaginationParams pagination, List<string>? employeeIds = null); // NEW
    Task CreateAsync(LeaveAllocation allocation);
    Task UpdateAsync(string id, LeaveAllocation allocation);
    Task DeleteAsync(string id);
    Task ClearAllAsync();
    Task DeleteByEmployeeIdAsync(string employeeId); // IMP-3
  }
}
