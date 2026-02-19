using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Features.Recruitment.Dtos;
using Employee.Application.Features.Recruitment.Mappers;

namespace Employee.Application.Features.Recruitment.Services
{
  public class JobVacancyService : IJobVacancyService
  {
    private readonly IJobVacancyRepository _repo;

    public JobVacancyService(IJobVacancyRepository repo)
    {
      _repo = repo;
    }

    public async Task<IEnumerable<JobVacancyResponseDto>> GetAllAsync()
    {
      var entities = await _repo.GetAllAsync();
      return entities.Select(e => e.ToDto());
    }

    public async Task<JobVacancyResponseDto?> GetByIdAsync(string id)
    {
      var entity = await _repo.GetByIdAsync(id);
      return entity?.ToDto();
    }

    public async Task CreateAsync(JobVacancyDto dto)
    {
      var entity = dto.ToEntity();
      await _repo.CreateAsync(entity);
    }

    public async Task UpdateAsync(string id, JobVacancyDto dto)
    {
      var entity = await _repo.GetByIdAsync(id)
          ?? throw new ValidationException("Tin tuyển dụng không tồn tại.");

      entity.Title = dto.Title;
      entity.Description = dto.Description;
      entity.Vacancies = dto.Vacancies;
      entity.ExpiredDate = dto.ExpiredDate;
      entity.Requirements = dto.Requirements;

      await _repo.UpdateAsync(entity);
    }

    public async Task DeleteAsync(string id)
    {
      await _repo.DeleteAsync(id);
    }

    public async Task CloseAsync(string id)
    {
      var entity = await _repo.GetByIdAsync(id)
          ?? throw new ValidationException("Tin tuyển dụng không tồn tại.");

      entity.Status = "Closed";
      await _repo.UpdateAsync(entity);
    }
  }
}
