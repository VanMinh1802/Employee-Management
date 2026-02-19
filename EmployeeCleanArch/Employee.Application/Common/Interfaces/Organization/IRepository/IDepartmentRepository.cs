using Employee.Domain.Entities.Organization;
using Employee.Application.Common.Models;

namespace Employee.Application.Common.Interfaces.Organization.IRepository
{
  public interface IDepartmentRepository
  {
    Task<Department?> GetByIdAsync(string id);
    Task CreateAsync(Department department);
    Task UpdateAsync(string id, Department department);
    Task DeleteAsync(string id);

    // Standardized Pagination
    Task<PagedResult<Department>> GetPagedAsync(PaginationParams pagination);

    // New: For optimized joins
    Task<Dictionary<string, string>> GetNamesByIdsAsync(List<string> ids);

    // New: Check if employee is a manager
    Task<bool> ExistsByManagerIdAsync(string managerId);

    // Hierarchy
    Task<List<Department>> GetChildrenAsync(string parentId);
    Task<List<Department>> GetAllActiveAsync();
    Task ClearAllAsync();
  }
}
