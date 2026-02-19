using Employee.Application.Features.Recruitment.Dtos;
using Employee.Domain.Entities.HumanResource;

namespace Employee.Application.Features.Recruitment.Mappers
{
  public static class CandidateMapper
  {
    public static CandidateResponseDto ToDto(this Candidate entity) => new()
    {
      Id = entity.Id,
      FullName = entity.FullName,
      Email = entity.Email,
      Phone = entity.Phone,
      JobVacancyId = entity.JobVacancyId,
      Status = entity.Status,
      ResumeUrl = entity.ResumeUrl,
      AppliedDate = entity.AppliedDate
    };

    public static Candidate ToEntity(this CandidateDto dto) => new()
    {
      FullName = dto.FullName,
      Email = dto.Email,
      Phone = dto.Phone,
      JobVacancyId = dto.JobVacancyId,
      ResumeUrl = dto.ResumeUrl
    };
  }
}
