using Carter;
using Employee.API.Common;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Features.Recruitment.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Employee.API.Endpoints.Recruitment
{
  public class CandidateEndpoints : ICarterModule
  {
    public void AddRoutes(IEndpointRouteBuilder app)
    {
      var group = app.MapGroup("/api/recruitment/candidates")
                     .WithTags("Recruitment - Candidates")
                     .RequireAuthorization(p => p.RequireRole("Admin", "HR"));

      group.MapGet("/by-vacancy/{vacancyId}", async (string vacancyId, ICandidateService service) =>
      {
        var result = await service.GetByVacancyIdAsync(vacancyId);
        return ResultUtils.Success(result, "Retrieved candidates successfully.");
      });

      group.MapGet("/{id}", async (string id, ICandidateService service) =>
      {
        var result = await service.GetByIdAsync(id);
        return result != null
            ? ResultUtils.Success(result)
            : ResultUtils.Fail("CANDIDATE_NOT_FOUND", "Candidate not found.");
      });

      group.MapPost("/", async ([FromBody] CandidateDto dto, ICandidateService service) =>
      {
        await service.CreateAsync(dto);
        return ResultUtils.Created("Candidate created successfully.");
      });

      group.MapPut("/{id}", async (string id, [FromBody] CandidateDto dto, ICandidateService service) =>
      {
        await service.UpdateAsync(id, dto);
        return ResultUtils.Success("Candidate updated successfully.");
      });

      group.MapPut("/{id}/status", async (string id, [FromBody] UpdateCandidateStatusDto dto, ICandidateService service) =>
      {
        await service.UpdateStatusAsync(id, dto.Status);
        return ResultUtils.Success("Candidate status updated.");
      });

      group.MapDelete("/{id}", async (string id, ICandidateService service) =>
      {
        await service.DeleteAsync(id);
        return ResultUtils.Success("Candidate deleted.");
      });
    }
  }
}
