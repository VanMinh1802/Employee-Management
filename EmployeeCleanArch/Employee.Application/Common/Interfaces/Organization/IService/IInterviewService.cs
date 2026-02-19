using Employee.Application.Features.Recruitment.Dtos;

namespace Employee.Application.Common.Interfaces.Organization.IService
{
  public interface IInterviewService
  {
    Task<IEnumerable<InterviewResponseDto>> GetByCandidateIdAsync(string candidateId);
    Task CreateAsync(InterviewDto dto);
    Task UpdateResultAsync(string id, UpdateInterviewResultDto dto);
    Task DeleteAsync(string id);
  }
}
