using Employee.Application.Features.Leave.Dtos;
using Employee.Domain.Entities.Leave;

namespace Employee.Application.Features.Leave.Mappers
{
    public static class LeaveRequestMapper
    {
        /// <summary>
        /// Chuyển Entity sang DTO (View)
        /// </summary>
        public static LeaveRequestDto ToDto(this LeaveRequest entity, string employeeName = "Unknown", string employeeCode = "Unknown", string avatarUrl = "", string approverName = "", string? leaveTypeName = null)
        {
            // Tính số ngày nghỉ (Cơ bản)
            // Logic nâng cao (trừ T7, CN) nên để trong Service, ở đây tính thô thôi
            double totalDays = (entity.ToDate - entity.FromDate).TotalDays + 1; // +1 vì tính cả ngày bắt đầu

            return new LeaveRequestDto
            {
                Id = entity.Id,
                EmployeeId = entity.EmployeeId,
                EmployeeName = employeeName,
                EmployeeCode = employeeCode,
                AvatarUrl = string.IsNullOrEmpty(avatarUrl) ? "assets/images/defaults/avatar-1.png" : avatarUrl,

                LeaveType = leaveTypeName ?? entity.LeaveType,
                FromDate = entity.FromDate,
                ToDate = entity.ToDate,
                TotalDays = totalDays > 0 ? totalDays : 0,

                Reason = entity.Reason,
                Status = entity.Status,
                ManagerComment = entity.ManagerComment,
                ApprovedBy = string.IsNullOrEmpty(approverName) ? entity.ApprovedBy : approverName, // 👈 Ưu tiên hiển thị tên,
                CreatedAt = entity.CreatedAt
            };
        }

        /// <summary>
        /// Chuyển CreateDto sang Entity (Tạo đơn mới)
        /// </summary>
        public static LeaveRequest ToEntity(this CreateLeaveRequestDto dto, string employeeId)
        {
            return new LeaveRequest
            {
                EmployeeId = employeeId,
                LeaveType = dto.LeaveType,
                FromDate = dto.FromDate,
                ToDate = dto.ToDate,
                Reason = dto.Reason,
                Status = "Pending", // Luôn là Pending khi mới tạo
                CreatedAt = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Cập nhật Entity từ UpdateDto (Nhân viên sửa đơn)
        /// </summary>
        public static void UpdateFromDto(this LeaveRequest entity, UpdateLeaveRequestDto dto)
        {
            entity.LeaveType = dto.LeaveType;
            entity.FromDate = dto.FromDate;
            entity.ToDate = dto.ToDate;
            entity.Reason = dto.Reason;
            // Lưu ý: Không cho sửa Status ở đây
            entity.UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Cập nhật Entity từ ReviewDto (Sếp duyệt đơn)
        /// </summary>
        public static void ReviewFromDto(this LeaveRequest entity, ReviewLeaveRequestDto dto, string managerId)
        {
            entity.Status = dto.Status;
            entity.ManagerComment = dto.ManagerComment;
            entity.ApprovedBy = managerId;
            entity.UpdatedAt = DateTime.UtcNow;
        }
    }
}