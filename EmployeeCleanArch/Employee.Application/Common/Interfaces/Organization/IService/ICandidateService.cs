using Employee.Application.Features.Recruitment.Dtos;

namespace Employee.Application.Common.Interfaces.Organization.IService
{
  public interface ICandidateService
  {
    Task<IEnumerable<CandidateResponseDto>> GetByVacancyIdAsync(string vacancyId);
    Task<CandidateResponseDto?> GetByIdAsync(string id);
    Task CreateAsync(CandidateDto dto);
    Task UpdateAsync(string id, CandidateDto dto);
    Task UpdateStatusAsync(string id, string status);
    Task DeleteAsync(string id);
  }
}
