using Employee.Domain.Entities.Common;

namespace Employee.Domain.Entities.Organization
{
  public class Department : BaseEntity
  {
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    // References
    public string? ManagerId { get; set; }
    public string? ParentId { get; set; } // Đệ quy
  }
}