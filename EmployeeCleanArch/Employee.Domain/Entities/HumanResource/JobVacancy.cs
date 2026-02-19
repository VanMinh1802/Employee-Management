using Employee.Domain.Entities.Common;

namespace Employee.Domain.Entities.HumanResource
{
  public class JobVacancy : BaseEntity
  {
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Vacancies { get; set; }
    public DateTime ExpiredDate { get; set; }
    public string Status { get; set; } = "Open"; // Open, Closed
    public List<string> Requirements { get; set; } = new();
  }
}
