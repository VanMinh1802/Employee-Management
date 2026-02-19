using Employee.Application.Features.Leave.Dtos;
using Employee.Domain.Entities.Leave;

namespace Employee.Application.Features.Leave.Mappers
{
  public static class LeaveTypeMapper
  {
    // 1. Entity -> DTO (View List)
    public static LeaveTypeDto ToDto(this LeaveType entity)
    {
      return new LeaveTypeDto
      {
        Id = entity.Id,
        Name = entity.Name,
        Code = entity.Code,
        DefaultDays = entity.DefaultDays,
        Description = entity.Description
      };
    }

    // 2. CreateDto -> Entity (Create)
    public static LeaveType ToEntity(this CreateLeaveTypeDto dto)
    {
      return new LeaveType
      {
        Name = dto.Name,
        // Code nên được sinh tự động hoặc chuẩn hóa (VD: "Annual Leave" -> "ANNUAL_LEAVE")
        // Ở đây giả sử FE gửi lên hoặc BE tự generate trong Service
        Code = dto.Name.ToUpper().Replace(" ", "_"),
        DefaultDays = dto.DefaultDays,
        Description = $"Auto-generated type for {dto.Name}",
        IsActive = true
      };
    }

    // 3. Update (Admin sửa cấu hình)
    public static void UpdateFromDto(this LeaveType entity, UpdateLeaveTypeDto dto)
    {
      entity.Name = dto.Name;
      entity.DefaultDays = dto.DefaultDays;
      entity.Description = dto.Description ?? string.Empty;
      // Code thường không cho sửa để tránh lỗi dữ liệu cũ
    }
  }
}