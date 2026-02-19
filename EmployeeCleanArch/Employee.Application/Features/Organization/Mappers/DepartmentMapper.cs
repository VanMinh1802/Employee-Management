using Employee.Application.Features.Organization.Dtos;
using Employee.Domain.Entities;
using Employee.Domain.Entities.Organization;

namespace Employee.Application.Features.Organization.Mappers
{
  public static class DepartmentMapper
  {
    // Chuyển từ Entity -> DTO (Để trả về cho Frontend)
    public static DepartmentDto? ToDto(this Department department)
    {
      if (department == null) return null;

      return new DepartmentDto
      {
        Id = department.Id,
        Name = department.Name,
        Code = department.Code,
        Description = department.Description,
        ManagerId = department.ManagerId,
        ParentId = department.ParentId,
        EmployeeCount = 0 // Không có navigation property, để mặc định
      };
    }

    // Chuyển từ DTO -> Entity (Để lưu xuống DB)
    public static Department ToEntity(this CreateDepartmentDto dto)
    {
      return new Department
      {
        Name = dto.Name ?? string.Empty,
        Code = dto.Code ?? string.Empty,
        Description = dto.Description ?? string.Empty,
        ManagerId = dto.ManagerId ?? string.Empty,
        ParentId = dto.ParentId,
        CreatedAt = DateTime.UtcNow
      };
    }
  }
}