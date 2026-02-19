using Employee.Application.Common.Models;
using Employee.Domain.Entities.Leave;

namespace Employee.Application.Common.Interfaces.Organization.IRepository;

public interface ILeaveRequestRepository
{
  Task<List<LeaveRequest>> GetByEmployeeIdAsync(string employeeId);
  Task<LeaveRequest?> GetByIdAsync(string id);

  Task CreateAsync(LeaveRequest request);
  Task UpdateAsync(string id, LeaveRequest request);
  Task DeleteAsync(string id);

  // New: Pagination support
  Task<PagedResult<LeaveRequest>> GetPagedAsync(PaginationParams pagination);

  // New: Check Overlap (Phase 10)
  Task<bool> ExistsOverlapAsync(string employeeId, DateTime from, DateTime to);
  Task ClearAllAsync();
  Task DeleteByEmployeeIdAsync(string employeeId); // IMP-3
}
