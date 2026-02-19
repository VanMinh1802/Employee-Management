using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Features.Recruitment.Dtos;
using Employee.Application.Features.Recruitment.Mappers;

namespace Employee.Application.Features.Recruitment.Services
{
  public class InterviewService : IInterviewService
  {
    private readonly IInterviewRepository _repo;

    public InterviewService(IInterviewRepository repo)
    {
      _repo = repo;
    }

    public async Task<IEnumerable<InterviewResponseDto>> GetByCandidateIdAsync(string candidateId)
    {
      var all = await _repo.GetAllAsync();
      return all.Where(i => i.CandidateId == candidateId).Select(i => i.ToDto());
    }

    public async Task CreateAsync(InterviewDto dto)
    {
      var entity = dto.ToEntity();
      await _repo.CreateAsync(entity);
    }

    public async Task UpdateResultAsync(string id, UpdateInterviewResultDto dto)
    {
      var all = await _repo.GetAllAsync();
      var entity = all.FirstOrDefault(i => i.Id == id)
          ?? throw new ValidationException("Lịch phỏng vấn không tồn tại.");

      var validStatuses = new[] { "Scheduled", "Completed", "Cancelled" };
      if (!validStatuses.Contains(dto.Status))
        throw new ValidationException($"Trạng thái không hợp lệ. Chỉ chấp nhận: {string.Join(", ", validStatuses)}");

      entity.Status = dto.Status;
      entity.Feedback = dto.Feedback;
      await _repo.UpdateAsync(entity);
    }

    public async Task DeleteAsync(string id)
    {
      await _repo.DeleteAsync(id);
    }
  }
}
