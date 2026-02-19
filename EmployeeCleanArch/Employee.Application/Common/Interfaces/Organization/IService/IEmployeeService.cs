using Employee.Application.Common.Models;
using Employee.Application.Features.HumanResource.Dtos;
using EmployeeEntity = Employee.Domain.Entities.HumanResource.EmployeeEntity;

namespace Employee.Application.Common.Interfaces.Organization.IService
{
  public interface IEmployeeService
  {

    Task<EmployeeDto> GetByIdAsync(string id);

    // New: Pagination support
    Task<PagedResult<EmployeeListDto>> GetPagedListAsync(PaginationParams pagination);

    // New: Lookup for dropdowns (search-as-you-type)
    Task<List<LookupDto>> GetLookupAsync(string? keyword = null);

    // New: Org Chart hierarchy (Person-based)
    Task<List<EmployeeOrgNodeDto>> GetOrgChartAsync();
  }
}