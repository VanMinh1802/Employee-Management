using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Features.Recruitment.Dtos;
using Employee.Application.Features.Recruitment.Mappers;

namespace Employee.Application.Features.Recruitment.Services
{
  public class CandidateService : ICandidateService
  {
    private readonly ICandidateRepository _repo;

    public CandidateService(ICandidateRepository repo)
    {
      _repo = repo;
    }

    public async Task<IEnumerable<CandidateResponseDto>> GetByVacancyIdAsync(string vacancyId)
    {
      var entities = await _repo.GetByVacancyIdAsync(vacancyId);
      return entities.Select(e => e.ToDto());
    }

    public async Task<CandidateResponseDto?> GetByIdAsync(string id)
    {
      var entity = await _repo.GetByIdAsync(id);
      return entity?.ToDto();
    }

    public async Task CreateAsync(CandidateDto dto)
    {
      var entity = dto.ToEntity();
      await _repo.CreateAsync(entity);
    }

    public async Task UpdateAsync(string id, CandidateDto dto)
    {
      var entity = await _repo.GetByIdAsync(id)
          ?? throw new ValidationException("Ứng viên không tồn tại.");

      entity.FullName = dto.FullName;
      entity.Email = dto.Email;
      entity.Phone = dto.Phone;
      entity.ResumeUrl = dto.ResumeUrl;

      await _repo.UpdateAsync(entity);
    }

    public async Task UpdateStatusAsync(string id, string status)
    {
      var entity = await _repo.GetByIdAsync(id)
          ?? throw new ValidationException("Ứng viên không tồn tại.");

      var validStatuses = new[] { "Applied", "Interviewing", "Test", "Hired", "Rejected" };
      if (!validStatuses.Contains(status))
        throw new ValidationException($"Trạng thái không hợp lệ. Chỉ chấp nhận: {string.Join(", ", validStatuses)}");

      entity.Status = status;
      await _repo.UpdateAsync(entity);
    }

    public async Task DeleteAsync(string id)
    {
      await _repo.DeleteAsync(id);
    }
  }
}
