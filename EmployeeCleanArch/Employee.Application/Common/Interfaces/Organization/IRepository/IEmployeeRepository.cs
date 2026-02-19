using Employee.Application.Common.Models;
using EmployeeEntity = Employee.Domain.Entities.HumanResource.EmployeeEntity;

namespace Employee.Application.Common.Interfaces.Organization.IRepository
{
  public interface IEmployeeRepository
  {
    Task<List<EmployeeEntity>> GetAllIncludingDeletedAsync();
    Task<EmployeeEntity?> GetByIdAsync(string id);
    Task CreateAsync(EmployeeEntity employee);
    Task UpdateAsync(string id, EmployeeEntity employee, int expectedVersion);
    Task DeleteAsync(string id);
    Task<bool> ExistsByCodeAsync(string code);

    // New: Pagination support
    Task<PagedResult<EmployeeEntity>> GetPagedAsync(PaginationParams pagination);

    // New: Lookup for dropdowns (search-as-you-type)
    Task<List<LookupDto>> GetLookupAsync(string? keyword = null, int limit = 20);

    // New: Optimized join - Get only names for specific IDs
    Task<Dictionary<string, (string Name, string Code)>> GetNamesByIdsAsync(List<string> ids);

    // New: Projection for PayrollProcessing - Get only active employee IDs
    Task<List<string>> GetActiveEmployeeIdsAsync();

    Task<List<EmployeeEntity>> GetAllAsync();

    // OPT-3: Direct filter by ManagerId (avoids loading all employees)
    Task<List<EmployeeEntity>> GetByManagerIdAsync(string managerId);

    Task ClearAllAsync();

    // IMP-1: Check references before delete
    Task<bool> ExistsByDepartmentIdAsync(string departmentId);
    Task<bool> ExistsByPositionIdAsync(string positionId);
  }
}
