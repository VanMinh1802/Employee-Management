using Employee.Application.Features.Organization.Dtos;
using Employee.Domain.Entities.Organization;
using Employee.Domain.Entities.ValueObjects; // Namespace chứa SalaryRange gốc

namespace Employee.Application.Features.Organization.Mappers
{
  public static class PositionMapper
  {
    // 1. Entity -> DTO (View)
    public static PositionDto ToDto(this Position entity)
    {
      if (entity == null) return null!; // Handle null safety

      return new PositionDto
      {
        Id = entity.Id,
        Title = entity.Title,
        Code = entity.Code,

        // Map Value Object -> DTO
        SalaryRange = entity.SalaryRange != null ? new SalaryRangeDto
        {
          Min = entity.SalaryRange.Min,
          Max = entity.SalaryRange.Max,
          Currency = entity.SalaryRange.Currency
        } : null,

        ParentId = entity.ParentId,
        // ParentTitle sẽ được gán ở Service sau khi query

        // EmployeeCount sẽ được gán ở Service sau khi query
        EmployeeCount = 0
      };
    }

    // 2. CreateDto -> Entity (Create)
    public static Position ToEntity(this CreatePositionDto dto)
    {
      return new Position
      {
        Title = dto.Title,
        Code = dto.Code,

        // Map DTO -> Value Object
        SalaryRange = dto.SalaryRange != null ? new SalaryRange
        {
          Min = dto.SalaryRange.Min,
          Max = dto.SalaryRange.Max,
          Currency = dto.SalaryRange.Currency
        } : new SalaryRange(), // Hoặc null tùy logic domain
        ParentId = dto.ParentId
      };
    }

    // 3. UpdateDto -> Entity (Update)
    public static void UpdateFromDto(this Position entity, UpdatePositionDto dto)
    {
      entity.Title = dto.Title;

      if (dto.SalaryRange != null)
      {
        // Vì Value Object là Immutable (Bất biến), ta new object mới
        entity.SalaryRange = new SalaryRange
        {
          Min = dto.SalaryRange.Min,
          Max = dto.SalaryRange.Max,
          Currency = dto.SalaryRange.Currency
        };
      }

      entity.ParentId = dto.ParentId;
    }
  }
}