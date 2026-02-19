using System.Security.Claims;
using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces;
using Employee.Application.Features.Auth.Dtos;
using Employee.Application.Features.Auth.Mappers;
using Employee.Domain.Entities.Auth;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Employee.Application.Features.Auth.Commands.RefreshToken
{
  public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, LoginResponseDto>
  {
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;

    public RefreshTokenCommandHandler(
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService)
    {
      _userManager = userManager;
      _tokenService = tokenService;
    }

    public async Task<LoginResponseDto> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
      // 1. Extract claims from expired access token
      var principal = _tokenService.GetPrincipalFromExpiredToken(request.AccessToken);
      if (principal == null)
        throw new ValidationException("Access token không hợp lệ.");

      var username = principal.Identity?.Name;
      if (string.IsNullOrEmpty(username))
        throw new ValidationException("Không tìm thấy thông tin user từ token.");

      // 2. Find user and validate refresh token
      var user = await _userManager.FindByNameAsync(username);
      if (user == null)
        throw new ValidationException("User không tồn tại.");

      if (user.RefreshToken != request.RefreshToken)
        throw new ValidationException("Refresh token không hợp lệ.");

      if (user.RefreshTokenExpiry < DateTime.UtcNow)
        throw new ValidationException("Refresh token đã hết hạn. Vui lòng đăng nhập lại.");

      // 3. Generate new tokens
      var roles = await _userManager.GetRolesAsync(user);
      var newAccessToken = _tokenService.GenerateJwtToken(user, roles);
      var newRefreshToken = _tokenService.GenerateRefreshToken();

      // 4. Save new refresh token
      user.RefreshToken = newRefreshToken;
      user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(7);
      await _userManager.UpdateAsync(user);

      return new LoginResponseDto
      {
        AccessToken = newAccessToken,
        RefreshToken = newRefreshToken,
        ExpiresIn = 86400,
        User = user.ToDto(roles)
      };
    }
  }
}
