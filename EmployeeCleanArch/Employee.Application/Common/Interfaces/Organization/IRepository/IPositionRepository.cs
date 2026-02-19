using Employee.Domain.Entities.Organization;
using Employee.Application.Common.Models;

namespace Employee.Application.Common.Interfaces.Organization.IRepository;

public interface IPositionRepository
{
  Task<Position?> GetByIdAsync(string id);
  Task CreateAsync(Position pos);
  Task UpdateAsync(string id, Position pos);
  Task DeleteAsync(string id);

  // Standardized Pagination
  Task<PagedResult<Position>> GetPagedAsync(PaginationParams pagination);

  // New: For optimized joins
  Task<Dictionary<string, string>> GetNamesByIdsAsync(List<string> ids);

  // Hierarchy
  Task<List<Position>> GetSubordinatesAsync(string parentId);
  Task<List<Position>> GetAllActiveAsync();
  Task ClearAllAsync();
}
