namespace Employee.Application.Features.Recruitment.Dtos
{
  public class CandidateDto
  {
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string JobVacancyId { get; set; } = string.Empty;
    public string ResumeUrl { get; set; } = string.Empty;
  }

  public class CandidateResponseDto
  {
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string JobVacancyId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ResumeUrl { get; set; } = string.Empty;
    public DateTime AppliedDate { get; set; }
  }

  public class UpdateCandidateStatusDto
  {
    public string Status { get; set; } = string.Empty; // Applied, Interviewing, Test, Hired, Rejected
  }
}
