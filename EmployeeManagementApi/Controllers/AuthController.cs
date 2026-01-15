using System.Security.Cryptography;//thu vien ma hoa
using System.Text;
using EmployeeManagementApi.Dtos;
using EmployeeManagementApi.Models;
using EmployeeManagementApi.Service;
using Microsoft.AspNetCore.Mvc;//thu vien de tao API controller
using Microsoft.Extensions.Options;//thu vien de lay cau hinh
using MongoDB.Driver;//thu vien de lam viec voi MongoDB

namespace EmployeeManagementApi.Controllers
{
    [ApiController]//api controller
    [Route("api/[controller]")]//duong dan API
    public class AuthController : ControllerBase
    {
        private readonly IMongoCollection<User> _userCollection;//dai dien cho collection User trong MongoDB
        private readonly ITokenService _tokenService;//dai dien cho TokenService

        public AuthController(IOptions<EmployeeDatabaseSettings> dbSettings, ITokenService tokenServie)
        {
            var mongoClient = new MongoClient(dbSettings.Value.ConnectionString);
            var mongoDatabase = mongoClient.GetDatabase(dbSettings.Value.DatabaseName);

            //tu tao collection co ten la Users
            _userCollection = mongoDatabase.GetCollection<User>("Users");
            _tokenService = tokenServie;
        }

        //POST: api/auth/register
        [HttpPost("register")]
        public async Task<ActionResult<string>> Register(RegisterDto registerDto)
        {
            //Kiem tra username da ton tai chua
            var exitingUser = await _userCollection.Find(x => x.Username == registerDto.Username.ToLower()).FirstOrDefaultAsync();
            if (exitingUser is not null)
            {
                return BadRequest("Username is already taken.");
            }

            //Tao ma hoa password
            using var hmac = new HMACSHA512();

            var user = new User
            {
                Username = registerDto.Username.ToLower(),
                PasswordHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(registerDto.Password)),
                PasswordSalt = hmac.Key,
                Role = (registerDto.Role.ToLower() == "admin") ? "Admin" : "User" //chi cho phep role la Admin hoac User
            };

            //luu user vao database
            await _userCollection.InsertOneAsync(user);

            //tra ve token luon de dang ky xong la dang nhap luon
            return Ok(new { token = _tokenService.CreateToken(user) });
        }

        //POST: api/auth/login
        [HttpPost("login")]
        public async Task<ActionResult<string>> Login(LoginDto loginDto)
        {
            //Tim user trong DB
            var user = await _userCollection.Find(x => x.Username == loginDto.Username.ToLower()).FirstOrDefaultAsync();
            if (user is null)
            {
                return Unauthorized("Invalid username.");
            }

            //Kiem tra password
            //Dung la cai salt luu trong DB de tao ra hmac moi
            using var hmac = new HMACSHA512(user.PasswordSalt);

            var ComputedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(loginDto.Password));

            //so sanh tu byte xem co giong nhau khong
            for (int i = 0; i < ComputedHash.Length; i++)
            {
                if (ComputedHash[i] != user.PasswordHash[i])
                {
                    return Unauthorized("Invalid password.");
                }
            }

            //neu dung het thi tra ve token
            return Ok(new { token = _tokenService.CreateToken(user) });
        }
    }
}
