using Employee.Application.Features.Attendance.Dtos;
using Employee.Domain.Entities.Attendance;

namespace Employee.Application.Features.Attendance.Mappers
{
    public static class ShiftMapper
    {
        public static ShiftDto ToDto(this Shift entity)
        {
            return new ShiftDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Code = entity.Code,
                // Format TimeSpan thành "hh:mm" cho đẹp
                StartTime = entity.StartTime.ToString(@"hh\:mm"),
                EndTime = entity.EndTime.ToString(@"hh\:mm"),
                BreakStartTime = entity.BreakStartTime.ToString(@"hh\:mm"),
                BreakEndTime = entity.BreakEndTime.ToString(@"hh\:mm"),

                GracePeriodMinutes = entity.GracePeriodMinutes,
                IsOvernight = entity.IsOvernight,
                StandardWorkingHours = entity.StandardWorkingHours,
                IsActive = entity.IsActive
            };
        }

        public static Shift ToEntity(this CreateShiftDto dto)
        {
            // Tính toán giờ công chuẩn tự động
            double hours = (dto.EndTime - dto.StartTime).TotalHours
                         - (dto.BreakEndTime - dto.BreakStartTime).TotalHours;

            if (dto.IsOvernight) hours += 24;

            return new Shift
            {
                Name = dto.Name,
                Code = dto.Code,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                BreakStartTime = dto.BreakStartTime,
                BreakEndTime = dto.BreakEndTime,
                GracePeriodMinutes = dto.GracePeriodMinutes,
                IsOvernight = dto.IsOvernight,
                StandardWorkingHours = Math.Max(0, hours),
                Description = dto.Description ?? string.Empty,
                IsActive = true
            };
        }

        public static void UpdateFromDto(this Shift entity, UpdateShiftDto dto)
        {
            entity.Name = dto.Name;
            entity.StartTime = dto.StartTime;
            entity.EndTime = dto.EndTime;
            entity.BreakStartTime = dto.BreakStartTime;
            entity.BreakEndTime = dto.BreakEndTime;
            entity.GracePeriodMinutes = dto.GracePeriodMinutes;
            entity.IsOvernight = dto.IsOvernight;
            entity.IsActive = dto.IsActive;

            // Recalculate working hours
            double hours = (dto.EndTime - dto.StartTime).TotalHours
                         - (dto.BreakEndTime - dto.BreakStartTime).TotalHours;
            if (dto.IsOvernight) hours += 24;
            entity.StandardWorkingHours = Math.Max(0, hours);
        }
    }
}