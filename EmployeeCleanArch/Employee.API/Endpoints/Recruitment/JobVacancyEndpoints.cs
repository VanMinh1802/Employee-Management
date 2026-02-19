using Carter;
using Employee.API.Common;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Features.Recruitment.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Employee.API.Endpoints.Recruitment
{
  public class JobVacancyEndpoints : ICarterModule
  {
    public void AddRoutes(IEndpointRouteBuilder app)
    {
      var group = app.MapGroup("/api/recruitment/vacancies")
                     .WithTags("Recruitment - Job Vacancies")
                     .RequireAuthorization(p => p.RequireRole("Admin", "HR"));

      group.MapGet("/", async (IJobVacancyService service) =>
      {
        var result = await service.GetAllAsync();
        return ResultUtils.Success(result, "Retrieved vacancies successfully.");
      });

      group.MapGet("/{id}", async (string id, IJobVacancyService service) =>
      {
        var result = await service.GetByIdAsync(id);
        return result != null
            ? ResultUtils.Success(result)
            : ResultUtils.Fail("VACANCY_NOT_FOUND", "Vacancy not found.");
      });

      group.MapPost("/", async ([FromBody] JobVacancyDto dto, IJobVacancyService service) =>
      {
        await service.CreateAsync(dto);
        return ResultUtils.Created("Job vacancy created successfully.");
      });

      group.MapPut("/{id}", async (string id, [FromBody] JobVacancyDto dto, IJobVacancyService service) =>
      {
        await service.UpdateAsync(id, dto);
        return ResultUtils.Success("Job vacancy updated successfully.");
      });

      group.MapPut("/{id}/close", async (string id, IJobVacancyService service) =>
      {
        await service.CloseAsync(id);
        return ResultUtils.Success("Job vacancy closed.");
      });

      group.MapDelete("/{id}", async (string id, IJobVacancyService service) =>
      {
        await service.DeleteAsync(id);
        return ResultUtils.Success("Job vacancy deleted.");
      });
    }
  }
}
