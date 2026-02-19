using Employee.Domain.Entities.Attendance;
using Employee.Application.Common.Models;

namespace Employee.Application.Common.Interfaces.Organization.IRepository
{
  public interface IShiftRepository
  {
    Task<Shift?> GetByIdAsync(string id);
    Task<Shift?> GetByCodeAsync(string code);
    Task<Shift?> GetShiftByDateAsync(string employeeId, DateTime date);
    Task CreateAsync(Shift shift);
    Task UpdateAsync(string id, Shift shift);
    Task DeleteAsync(string id);
    Task<PagedResult<Shift>> GetPagedAsync(PaginationParams pagination);
    Task ClearAllAsync();
  }
}