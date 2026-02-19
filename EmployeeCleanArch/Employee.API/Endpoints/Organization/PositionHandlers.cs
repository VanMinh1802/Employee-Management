using Employee.API.Common; // ResultUtils
using Employee.Domain.Constants; // ErrorCodes
using Employee.Application.Features.Organization.Dtos;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace Employee.API.Endpoints.Organization
{
  public static class PositionHandlers
  {
    // 1. GET PAGED
    public static async Task<IResult> GetPaged(
        [AsParameters] PaginationParams pagination,
        IPositionService service)
    {
      var result = await service.GetPagedAsync(pagination);
      return ResultUtils.Success(result);
    }

    public static async Task<IResult> GetTree(IPositionService service)
    {
      var tree = await service.GetTreeAsync();
      return ResultUtils.Success(tree);
    }

    // 2. GET BY ID
    public static async Task<IResult> GetById(string id, IPositionService service)
    {
      var item = await service.GetByIdAsync(id);
      return ResultUtils.Success(item);
    }

    // 3. CREATE
    public static async Task<IResult> Create([FromBody] CreatePositionDto dto, IPositionService service)
    {
      var id = await service.CreateAsync(dto);
      return ResultUtils.Created(id, "Position created successfully.");
    }

    // 4. UPDATE
    public static async Task<IResult> Update(string id, [FromBody] UpdatePositionDto dto, IPositionService service)
    {
      // Validate ID trên URL và Body phải khớp nhau
      if (id != dto.Id)
      {
        return ResultUtils.Fail(ErrorCodes.InvalidData, "DevLog: URL ID mismatch.");
      }

      await service.UpdateAsync(id, dto);
      return ResultUtils.Success("Position updated successfully.");
    }

    // 5. DELETE
    public static async Task<IResult> Delete(string id, IPositionService service)
    {
      await service.DeleteAsync(id);
      return ResultUtils.Success("Position deleted successfully.");
    }
  }
}