using Employee.Domain.Entities.Common;

namespace Employee.Domain.Entities.HumanResource
{
  public class Interview : BaseEntity
  {
    public string CandidateId { get; set; } = null!;
    public string InterviewerId { get; set; } = null!; // EmployeeId
    public DateTime ScheduledTime { get; set; }
    public int DurationMinutes { get; set; } = 60;
    public string Location { get; set; } = "Online";
    public string Status { get; set; } = "Scheduled"; // Scheduled, Completed, Cancelled
    public string Feedback { get; set; } = string.Empty;
  }
}
