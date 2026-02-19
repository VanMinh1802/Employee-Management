using Employee.Application.Features.Auth.Dtos;
using Employee.Domain.Entities.Auth;

namespace Employee.Application.Features.Auth.Mappers
{
    public static class UserMapper
    {
        /// <summary>
        /// Chuyển ApplicationUser sang UserDto (Output)
        /// </summary>
        public static UserDto ToDto(this ApplicationUser user, IList<string> roles)
        {
            // 🔥 Logic BA: Check xem user có đang bị khóa không?
            // Nếu LockoutEnd không có giá trị HOẶC thời gian khóa đã qua -> Active
            bool isActive = !user.LockoutEnd.HasValue || user.LockoutEnd.Value <= DateTimeOffset.UtcNow;

            return new UserDto
            {
                Id = user.Id.ToString(),
                Username = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,
                EmployeeId = user.EmployeeId,
                Roles = roles,
                IsActive = isActive // 👉 Map trường mới này vào
            };
        }

        /// <summary>
        /// Chuyển RegisterDto sang ApplicationUser (Input - Tạo mới)
        /// </summary>
        public static ApplicationUser ToEntity(this RegisterDto dto)
        {
            return new ApplicationUser
            {
                UserName = dto.Username,
                Email = dto.Email,
                FullName = dto.FullName,
                EmployeeId = dto.EmployeeId,

                // Các thiết lập mặc định cho Identity User
                EmailConfirmed = true, // Với Internal App, thường mặc định True luôn cho tiện
                LockoutEnabled = true, // Cho phép user này bị khóa (quan trọng cho tính năng Offboarding)
                PhoneNumberConfirmed = false,
                TwoFactorEnabled = false
            };
        }
    }
}