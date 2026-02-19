using Employee.API.Common;
using Employee.Domain.Constants;
using Employee.Application.Common.Models;
using Employee.Application.Features.HumanResource.Dtos;
using Employee.Application.Common.Interfaces.Organization.IService;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Employee.Application.Features.HumanResource.Commands.CreateEmployee;
using Employee.Application.Features.HumanResource.Commands.UpdateEmployee;
using Employee.Application.Features.HumanResource.Commands.DeleteEmployee;

namespace Employee.API.Endpoints.HumanResource
{
  public static class EmployeeHandlers
  {

    public static async Task<IResult> GetPagedList(
      [FromBody] PaginationParams pagination,
      IEmployeeService service)
    {
      var result = await service.GetPagedListAsync(pagination);
      return ResultUtils.Success(result, "Retrieved paginated employee list successfully.");
    }

    public static async Task<IResult> GetLookup(
      [FromQuery] string? keyword,
      IEmployeeService service)
    {
      var result = await service.GetLookupAsync(keyword);
      return ResultUtils.Success(result, "Retrieved employee lookup successfully.");
    }

    // 2. GET BY ID
    public static async Task<IResult> GetById(string id, IEmployeeService service)
    {
      var emp = await service.GetByIdAsync(id);
      return ResultUtils.Success(emp);
    }

    // 3. CREATE (CQRS - Using MediatR)
    public static async Task<IResult> Create([FromBody] CreateEmployeeDto dto, ISender sender)
    {
      var command = new CreateEmployeeCommand
      {
        EmployeeCode = dto.EmployeeCode,
        FullName = dto.FullName,
        Email = dto.Email,
        AvatarUrl = dto.AvatarUrl,
        PersonalInfo = dto.PersonalInfo,
        JobDetails = dto.JobDetails,
        BankDetails = dto.BankDetails
      };

      var result = await sender.Send(command);
      return ResultUtils.Created(result, "Employee created successfully via CQRS.");
    }

    // 4. UPDATE (CQRS - Using MediatR)
    public static async Task<IResult> Update(string id, [FromBody] UpdateEmployeeDto dto, ISender sender)
    {
      if (id != dto.Id)
      {
        return ResultUtils.Fail(ErrorCodes.InvalidData, "DevLog: URL ID mismatch.");
      }

      var command = new UpdateEmployeeCommand
      {
        Id = dto.Id,
        FullName = dto.FullName,
        Email = dto.Email,
        AvatarUrl = dto.AvatarUrl,
        Version = dto.Version,
        PersonalInfo = dto.PersonalInfo,
        JobDetails = dto.JobDetails,
        BankDetails = dto.BankDetails
      };

      await sender.Send(command);
      return ResultUtils.Success("Employee updated successfully via CQRS.");
    }

    // 5. DELETE (CQRS - Using MediatR)
    public static async Task<IResult> Delete(string id, ISender sender)
    {
      var command = new DeleteEmployeeCommand(id);
      await sender.Send(command);

      return ResultUtils.Success("Employee deleted successfully via CQRS.");
    }

    // 6. ORG CHART (Person-based hierarchy)
    public static async Task<IResult> GetOrgChart(IEmployeeService service)
    {
      var chart = await service.GetOrgChartAsync();
      return ResultUtils.Success(chart, "Retrieved employee organizational chart successfully.");
    }
  }
}