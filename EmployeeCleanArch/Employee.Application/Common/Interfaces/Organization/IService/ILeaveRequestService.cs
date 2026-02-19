using Employee.Application.Common.Models;
using Employee.Application.Features.Leave.Dtos;

namespace Employee.Application.Common.Interfaces.Organization.IService
{
  public interface ILeaveRequestService
  {
    Task<PagedResult<LeaveRequestListDto>> GetPagedListAsync(PaginationParams pagination);
    Task<IEnumerable<LeaveRequestDto>> GetByEmployeeIdAsync(string employeeId);
    Task<LeaveRequestDto> GetByIdAsync(string id);
    Task<LeaveRequestDto> CreateAsync(string employeeId, CreateLeaveRequestDto dto);
    Task UpdateAsync(string id, string employeeId, UpdateLeaveRequestDto dto);
    Task CancelAsync(string id, string employeeId);
    Task<bool> ExistsOverlapAsync(string employeeId, DateTime from, DateTime to);
    Task ApproveAsync(string id);
    Task RejectAsync(string id, string reason);
  }
}