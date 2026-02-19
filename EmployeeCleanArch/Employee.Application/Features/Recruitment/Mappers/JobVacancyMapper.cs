using Employee.Application.Features.Recruitment.Dtos;
using Employee.Domain.Entities.HumanResource;

namespace Employee.Application.Features.Recruitment.Mappers
{
  public static class JobVacancyMapper
  {
    public static JobVacancyResponseDto ToDto(this JobVacancy entity) => new()
    {
      Id = entity.Id,
      Title = entity.Title,
      Description = entity.Description,
      Vacancies = entity.Vacancies,
      ExpiredDate = entity.ExpiredDate,
      Status = entity.Status,
      Requirements = entity.Requirements,
      CreatedAt = entity.CreatedAt
    };

    public static JobVacancy ToEntity(this JobVacancyDto dto) => new()
    {
      Title = dto.Title,
      Description = dto.Description,
      Vacancies = dto.Vacancies,
      ExpiredDate = dto.ExpiredDate,
      Requirements = dto.Requirements
    };
  }
}
