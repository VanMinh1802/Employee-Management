using Employee.Application.Features.Organization.Dtos;
using Employee.Application.Common.Models;

namespace Employee.Application.Common.Interfaces.Organization.IService
{
  public interface IPositionService
  {
    Task<PagedResult<PositionDto>> GetPagedAsync(PaginationParams pagination);

    Task<PositionDto> GetByIdAsync(string id);

    // Trả về ID của Position vừa tạo
    Task<string> CreateAsync(CreatePositionDto dto);

    Task UpdateAsync(string id, UpdatePositionDto dto);

    Task DeleteAsync(string id);

    Task<List<PositionNodeDto>> GetTreeAsync();
  }
}