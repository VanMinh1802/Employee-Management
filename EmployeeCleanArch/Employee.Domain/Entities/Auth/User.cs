using AspNetCore.Identity.MongoDbCore.Models; // Namespace của thư viện
using MongoDbGenericRepository.Attributes;

namespace Employee.Domain.Entities.Auth
{
  // CollectionName giúp định nghĩa tên bảng trong MongoDB
  [CollectionName("users")]
  public class ApplicationUser : MongoIdentityUser<Guid>
  {
    // Class cha đã có sẵn: UserName, Email, PasswordHash, Roles...
    // Bạn chỉ cần thêm các trường riêng của dự án:

    public string FullName { get; set; } = string.Empty;

    // Liên kết với bảng Nhân viên (1 User - 1 Employee)
    public string? EmployeeId { get; set; }

    // NEW-2: Refresh Token
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiry { get; set; }
  }
}