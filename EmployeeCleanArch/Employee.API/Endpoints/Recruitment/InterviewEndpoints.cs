using Carter;
using Employee.API.Common;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Features.Recruitment.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Employee.API.Endpoints.Recruitment
{
  public class InterviewEndpoints : ICarterModule
  {
    public void AddRoutes(IEndpointRouteBuilder app)
    {
      var group = app.MapGroup("/api/recruitment/interviews")
                     .WithTags("Recruitment - Interviews")
                     .RequireAuthorization(p => p.RequireRole("Admin", "HR"));

      group.MapGet("/by-candidate/{candidateId}", async (string candidateId, IInterviewService service) =>
      {
        var result = await service.GetByCandidateIdAsync(candidateId);
        return ResultUtils.Success(result, "Retrieved interviews successfully.");
      });

      group.MapPost("/", async ([FromBody] InterviewDto dto, IInterviewService service) =>
      {
        await service.CreateAsync(dto);
        return ResultUtils.Created("Interview scheduled successfully.");
      });

      group.MapPut("/{id}/result", async (string id, [FromBody] UpdateInterviewResultDto dto, IInterviewService service) =>
      {
        await service.UpdateResultAsync(id, dto);
        return ResultUtils.Success("Interview result updated.");
      });

      group.MapDelete("/{id}", async (string id, IInterviewService service) =>
      {
        await service.DeleteAsync(id);
        return ResultUtils.Success("Interview deleted.");
      });
    }
  }
}
