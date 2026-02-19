using Employee.Application.Features.Leave.Dtos;
using Employee.Domain.Entities.Leave;

namespace Employee.Application.Features.Leave.Mappers
{
  public static class LeaveAllocationMapper
  {
    // 1. Entity -> DTO (View Balance)
    // Cần truyền thêm leaveTypeName và thông tin nhân viên
    public static LeaveAllocationDto ToDto(this LeaveAllocation entity, string leaveTypeName, string employeeName = "", string employeeCode = "")
    {
      return new LeaveAllocationDto
      {
        Id = entity.Id,
        EmployeeId = entity.EmployeeId,
        LeaveTypeId = entity.LeaveTypeId,
        EmployeeName = string.IsNullOrEmpty(employeeName) ? entity.EmployeeId : employeeName, // Fallback to ID if name missing
        EmployeeCode = employeeCode,
        LeaveTypeName = leaveTypeName,
        Year = entity.Year,
        TotalDays = entity.NumberOfDays,
        AccruedDays = entity.AccruedDays,
        UsedDays = entity.UsedDays,

        // Computed: Số ngày còn lại
        RemainingDays = (entity.NumberOfDays + entity.AccruedDays) - entity.UsedDays
      };
    }

    // 2. CreateDto -> Entity (Cấp phép đầu năm)
    public static LeaveAllocation ToEntity(this CreateAllocationDto dto)
    {
      return new LeaveAllocation
      {
        EmployeeId = dto.EmployeeId,
        LeaveTypeId = dto.LeaveTypeId,
        NumberOfDays = dto.NumberOfDays,
        Year = dto.Year.ToString(),
        UsedDays = 0 // Mới cấp thì chưa dùng
      };
    }

    // 3. Update (Sửa sai sót)
    public static void UpdateFromDto(this LeaveAllocation entity, UpdateAllocationDto dto)
    {
      entity.NumberOfDays = dto.NumberOfDays;
    }
  }
}