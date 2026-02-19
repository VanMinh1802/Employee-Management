using Employee.Domain.Entities.Leave;
using Employee.Application.Common.Models;

namespace Employee.Application.Common.Interfaces.Organization.IRepository
{
  public interface ILeaveTypeRepository
  {
    Task<LeaveType?> GetByIdAsync(string id);
    Task<LeaveType?> GetByCodeAsync(string code);
    Task CreateAsync(LeaveType leaveType);
    Task UpdateAsync(string id, LeaveType leaveType);
    Task DeleteAsync(string id);

    // Standardized Pagination
    Task<PagedResult<LeaveType>> GetPagedAsync(PaginationParams pagination);
    Task ClearAllAsync();
  }
}
