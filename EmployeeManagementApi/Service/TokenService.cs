using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EmployeeManagementApi.Models;
using Microsoft.IdentityModel.Tokens;

namespace EmployeeManagementApi.Service
{
    public class TokenService : ITokenService
    {
        // Khai báo khóa bảo mật sử dụng để ký JWT
        private readonly SymmetricSecurityKey _key;

        public TokenService(IConfiguration config)
        {
            //lay chuoi bi mat tu cau hinh
            _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["TokenKey"]!));
        }

        public string CreateToken(User user)
        {
            //tao danh sach claim (thong tin ve nguoi dung)
            var claims = new List<Claim>
            {
                //luu thong tin id va username cua nguoi dung vao claim
                new Claim(JwtRegisteredClaimNames.NameId, user.Username),
                //ClaimType.Role chuan cua .NET cho vai tro nguoi dung
                new Claim(ClaimTypes.Role, user.Role)
            };

            //tao chu ky so cho token
            var creds = new SigningCredentials(_key, SecurityAlgorithms.HmacSha512Signature);

            //mo ta token
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),//thong tin ve nguoi dung
                Expires = DateTime.Now.AddDays(7),//ve co hieu luc trong 7 ngay
                SigningCredentials = creds//ky so token
            };

            //in ve ra
            var tokenHandler = new JwtSecurityTokenHandler();//tao token handler
            var token = tokenHandler.CreateToken(tokenDescriptor);//tao token

            //tra ve token duoi dang chuoi
            return tokenHandler.WriteToken(token);
        }
    }
}
