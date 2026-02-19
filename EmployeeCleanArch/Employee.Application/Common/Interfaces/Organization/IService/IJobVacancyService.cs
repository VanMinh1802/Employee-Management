using Employee.Application.Features.Recruitment.Dtos;

namespace Employee.Application.Common.Interfaces.Organization.IService
{
  public interface IJobVacancyService
  {
    Task<IEnumerable<JobVacancyResponseDto>> GetAllAsync();
    Task<JobVacancyResponseDto?> GetByIdAsync(string id);
    Task CreateAsync(JobVacancyDto dto);
    Task UpdateAsync(string id, JobVacancyDto dto);
    Task DeleteAsync(string id);
    Task CloseAsync(string id);
  }
}
