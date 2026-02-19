using Employee.Application.Common.Exceptions;
using Employee.Domain.Entities.Auth;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Employee.Application.Features.Auth.Commands.ResetPassword
{
  public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand>
  {
    private readonly UserManager<ApplicationUser> _userManager;

    public ResetPasswordCommandHandler(UserManager<ApplicationUser> userManager)
    {
      _userManager = userManager;
    }

    public async Task Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
      var user = await _userManager.FindByEmailAsync(request.Email.Trim());
      if (user == null)
        throw new ValidationException("Email không tồn tại trong hệ thống.");

      var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
      if (!result.Succeeded)
      {
        var errors = string.Join(", ", result.Errors.Select(e => e.Description));
        throw new ValidationException($"Đặt lại mật khẩu thất bại: {errors}");
      }
    }
  }
}
