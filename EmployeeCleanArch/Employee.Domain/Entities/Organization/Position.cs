using Employee.Domain.Entities.Common;
using Employee.Domain.Entities.ValueObjects;

namespace Employee.Domain.Entities.Organization
{
  public class Position : BaseEntity
  {
    public string Title { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;

    // Nhúng Value Object
    public SalaryRange SalaryRange { get; set; } = new();

    public string? ParentId { get; set; } // Chức vụ cấp trên trực tiếp
  }
}