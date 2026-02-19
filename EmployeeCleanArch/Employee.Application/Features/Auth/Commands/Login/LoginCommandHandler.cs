using Employee.Application.Common.Exceptions;
using Employee.Application.Features.Auth.Dtos;
using Employee.Application.Features.Auth.Mappers;
using Employee.Application.Common.Interfaces;
using Employee.Domain.Entities.Auth;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Employee.Application.Features.Auth.Commands.Login
{
  public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponseDto>
  {
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;

    public LoginCommandHandler(
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService)
    {
      _userManager = userManager;
      _tokenService = tokenService;
    }

    public async Task<LoginResponseDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
      // 1. Tìm theo Username trước
      var user = await _userManager.FindByNameAsync(request.Username.Trim());

      // 2. Nếu không thấy, thử tìm theo Email
      if (user == null)
      {
        user = await _userManager.FindByEmailAsync(request.Username.Trim());
      }

      if (user == null)
      {
        throw new ValidationException("Tài khoản không tồn tại.");
      }

      // Check user bị khóa
      if (user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow)
      {
        throw new ValidationException("Tài khoản đã bị khóa. Liên hệ Admin.");
      }

      if (!await _userManager.CheckPasswordAsync(user, request.Password))
      {
        throw new ValidationException("Mật khẩu không đúng.");
      }

      var roles = await _userManager.GetRolesAsync(user);
      var token = _tokenService.GenerateJwtToken(user, roles);

      // NEW-2: Generate + save refresh token
      var refreshToken = _tokenService.GenerateRefreshToken();
      user.RefreshToken = refreshToken;
      user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(7);
      await _userManager.UpdateAsync(user);

      return new LoginResponseDto
      {
        AccessToken = token,
        RefreshToken = refreshToken,
        ExpiresIn = 86400,
        User = user.ToDto(roles)
      };
    }
  }
}
