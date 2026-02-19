using Xunit;
using Moq;
using Employee.Application.Features.Auth.Commands.ForgotPassword;
using Employee.Application.Features.Auth.Commands.ResetPassword;
using Employee.Domain.Entities.Auth;
using Microsoft.AspNetCore.Identity;
using System.Threading;
using System.Threading.Tasks;
using Employee.Application.Common.Exceptions;
using System.Collections.Generic;
using System;
using System.Linq;
using Employee.Application.Common.Interfaces; // For IEmailService

namespace Employee.UnitTests.Features.Auth.Commands
{
  public class AuthCommandTests
  {
    private readonly Mock<UserManager<ApplicationUser>> _mockUserManager;
    private readonly Mock<IEmailService> _mockEmailService; // NEW
    private readonly ForgotPasswordCommandHandler _forgotHandler;
    private readonly ResetPasswordCommandHandler _resetHandler;

    public AuthCommandTests()
    {
      var store = new Mock<IUserStore<ApplicationUser>>();
      // Fix CS8625: Pass null! or valid objects to avoid nullable warnings
      _mockUserManager = new Mock<UserManager<ApplicationUser>>(
          store.Object, null!, null!, null!, null!, null!, null!, null!, null!);

      _mockEmailService = new Mock<IEmailService>(); // NEW

      _forgotHandler = new ForgotPasswordCommandHandler(_mockUserManager.Object, _mockEmailService.Object); // Updated
      _resetHandler = new ResetPasswordCommandHandler(_mockUserManager.Object);
    }

    // --- Forgot Password Tests ---

    [Fact]
    public async Task ForgotPassword_ValidEmail_ShouldReturnToken()
    {
      // Arrange
      var email = "user@example.com";
      var user = new ApplicationUser { Email = email };
      var token = "reset_token";

      _mockUserManager.Setup(x => x.FindByEmailAsync(email)).ReturnsAsync(user);
      _mockUserManager.Setup(x => x.GeneratePasswordResetTokenAsync(user)).ReturnsAsync(token);

      // Act
      var result = await _forgotHandler.Handle(new ForgotPasswordCommand { Email = email }, CancellationToken.None);

      // Assert
      Assert.Equal(token, result);
      // Verify Email Sent
      _mockEmailService.Verify(x => x.SendAsync(email, It.IsAny<string>(), It.IsAny<string>(), false), Times.Once);
    }

    [Fact]
    public async Task ForgotPassword_InvalidEmail_ShouldThrow()
    {
      // Arrange
      var email = "unknown@example.com";
      _mockUserManager.Setup(x => x.FindByEmailAsync(email)).ReturnsAsync((ApplicationUser?)null);

      // Act & Assert
      await Assert.ThrowsAsync<ValidationException>(() => _forgotHandler.Handle(new ForgotPasswordCommand { Email = email }, CancellationToken.None));
    }

    // --- Reset Password Tests ---

    [Fact]
    public async Task ResetPassword_ValidToken_ShouldSucceed()
    {
      // Arrange
      var command = new ResetPasswordCommand { Email = "user@example.com", Token = "valid_token", NewPassword = "NewPassword123!" };
      var user = new ApplicationUser { Email = command.Email };

      _mockUserManager.Setup(x => x.FindByEmailAsync(command.Email)).ReturnsAsync(user);
      _mockUserManager.Setup(x => x.ResetPasswordAsync(user, command.Token, command.NewPassword))
          .ReturnsAsync(IdentityResult.Success);

      // Act
      await _resetHandler.Handle(command, CancellationToken.None);

      // Assert
      _mockUserManager.Verify(x => x.ResetPasswordAsync(user, command.Token, command.NewPassword), Times.Once);
    }

    [Fact]
    public async Task ResetPassword_InvalidEmail_ShouldThrow()
    {
      // Arrange
      var command = new ResetPasswordCommand { Email = "unknown@example.com", Token = "valid_token", NewPassword = "NewPassword123!" };
      _mockUserManager.Setup(x => x.FindByEmailAsync(command.Email)).ReturnsAsync((ApplicationUser?)null);

      // Act & Assert
      await Assert.ThrowsAsync<ValidationException>(() => _resetHandler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task ResetPassword_InvalidToken_ShouldThrow()
    {
      // Arrange
      var command = new ResetPasswordCommand { Email = "user@example.com", Token = "invalid_token", NewPassword = "NewPassword123!" };
      var user = new ApplicationUser { Email = command.Email };

      _mockUserManager.Setup(x => x.FindByEmailAsync(command.Email)).ReturnsAsync(user);
      _mockUserManager.Setup(x => x.ResetPasswordAsync(user, command.Token, command.NewPassword))
          .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Invalid token" }));

      // Act & Assert
      var ex = await Assert.ThrowsAsync<ValidationException>(() => _resetHandler.Handle(command, CancellationToken.None));
      Assert.Contains("Invalid token", ex.Message);
    }
  }
}
