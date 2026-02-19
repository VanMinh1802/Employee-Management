using Employee.Application.Features.Organization.Dtos;
using Employee.Domain.Entities.Organization;
using Employee.Application.Common.Models;

namespace Employee.Application.Common.Interfaces.Organization.IService;

public interface IDepartmentService
{
  Task<PagedResult<DepartmentDto>> GetPagedAsync(PaginationParams pagination);
  Task<DepartmentDto> GetByIdAsync(string id);
  Task<DepartmentDto> CreateAsync(CreateDepartmentDto dept);
  Task UpdateAsync(string id, UpdateDepartmentDto dept);
  Task DeleteAsync(string id);
  Task<List<DepartmentNodeDto>> GetTreeAsync();
}