using Employee.API.Common;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Features.Organization.Dtos;
using Employee.Domain.Constants;
using Employee.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;
using MiniValidation;

namespace Employee.API.Endpoints.Organization;

public static class DepartmentHandlers
{
  public static async Task<IResult> GetPaged(
      [AsParameters] PaginationParams pagination,
      IDepartmentService service)
  {
    var result = await service.GetPagedAsync(pagination);
    return ResultUtils.Success(result);
  }

  public static async Task<IResult> GetTree(IDepartmentService service)
  {
    var tree = await service.GetTreeAsync();
    return ResultUtils.Success(tree);
  }

  public static async Task<IResult> GetById(string id, IDepartmentService service)
  {
    var dept = await service.GetByIdAsync(id);
    return ResultUtils.Success(dept);
  }

  public static async Task<IResult> Create([FromBody] CreateDepartmentDto dto, IDepartmentService service)
  {
    // Service tự lo việc check trùng tên phòng ban
    var id = await service.CreateAsync(dto);
    return ResultUtils.Created(id);
  }

  public static async Task<IResult> Update(string id, [FromBody] UpdateDepartmentDto dto, IDepartmentService service)
  {
    if (id != dto.Id)
      return ResultUtils.Fail(ErrorCodes.InvalidData, "DevLog: ID Mismatch");

    await service.UpdateAsync(id, dto);
    return ResultUtils.Success("Updated successfully");
  }

  public static async Task<IResult> Delete(string id, IDepartmentService service)
  {
    // Service lo việc check: Có nhân viên nào đang thuộc phòng này không? (Logic BA [cite: 79])
    await service.DeleteAsync(id);
    return ResultUtils.Success("Deleted successfully");
  }
}