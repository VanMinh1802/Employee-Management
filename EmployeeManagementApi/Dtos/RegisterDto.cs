using System.ComponentModel.DataAnnotations;//thu vien kiem tra du lieu

namespace EmployeeManagementApi.Dtos
{
    public class RegisterDto
    {
        [Required]
        public string Username { get; set; } = null!;

        [Required]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải từ 6 ký tự")]
        public string Password { get; set; } = null!;

        public string Role { get; set; } = "User";//mac dinh la User, co the thay doi thanh Admin de phan quyen
    }
}
