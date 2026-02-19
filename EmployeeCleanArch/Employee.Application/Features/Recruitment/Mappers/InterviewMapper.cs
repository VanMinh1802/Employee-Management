using Employee.Application.Features.Recruitment.Dtos;
using Employee.Domain.Entities.HumanResource;

namespace Employee.Application.Features.Recruitment.Mappers
{
  public static class InterviewMapper
  {
    public static InterviewResponseDto ToDto(this Interview entity) => new()
    {
      Id = entity.Id,
      CandidateId = entity.CandidateId,
      InterviewerId = entity.InterviewerId,
      ScheduledTime = entity.ScheduledTime,
      DurationMinutes = entity.DurationMinutes,
      Location = entity.Location,
      Status = entity.Status,
      Feedback = entity.Feedback
    };

    public static Interview ToEntity(this InterviewDto dto) => new()
    {
      CandidateId = dto.CandidateId,
      InterviewerId = dto.InterviewerId,
      ScheduledTime = dto.ScheduledTime,
      DurationMinutes = dto.DurationMinutes,
      Location = dto.Location
    };
  }
}
