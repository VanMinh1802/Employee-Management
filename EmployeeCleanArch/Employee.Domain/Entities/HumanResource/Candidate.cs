using Employee.Domain.Entities.Common;

namespace Employee.Domain.Entities.HumanResource
{
  public class Candidate : BaseEntity
  {
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string JobVacancyId { get; set; } = null!;
    public string Status { get; set; } = "Applied"; // Applied, Interviewing, Test, Hired, Rejected
    public string ResumeUrl { get; set; } = string.Empty;
    public DateTime AppliedDate { get; set; } = DateTime.UtcNow;
  }
}
