using Employee.Application.Common.Exceptions;
using Employee.Application.Features.Auth.Dtos;
using Employee.Application.Features.Auth.Mappers;
using Employee.Domain.Entities.Auth;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Employee.Application.Features.Auth.Commands.Register
{
  public class RegisterCommandHandler : IRequestHandler<RegisterCommand, string>
  {
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;

    public RegisterCommandHandler(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager)
    {
      _userManager = userManager;
      _roleManager = roleManager;
    }

    public async Task<string> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
      var existingUser = await _userManager.FindByNameAsync(request.Username);
      if (existingUser != null) throw new ConflictException("Username đã tồn tại");

      // Check email trùng
      if (!string.IsNullOrEmpty(request.Email))
      {
        var existingEmail = await _userManager.FindByEmailAsync(request.Email);
        if (existingEmail != null) throw new ConflictException("Email đã tồn tại");
      }

      // Map manual from Command to Entity
      var user = new ApplicationUser
      {
        UserName = request.Username,
        Email = request.Email,
        FullName = request.FullName,
        EmployeeId = request.EmployeeId,
        EmailConfirmed = true,
        LockoutEnabled = true,
        PhoneNumberConfirmed = false,
        TwoFactorEnabled = false
      };

      var result = await _userManager.CreateAsync(user, request.Password);
      if (!result.Succeeded) throw new ValidationException(string.Join(", ", result.Errors.Select(e => e.Description)));

      if (!await _roleManager.RoleExistsAsync("Employee"))
        await _roleManager.CreateAsync(new ApplicationRole("Employee"));

      await _userManager.AddToRoleAsync(user, "Employee");

      return user.Id.ToString();
    }
  }
}
