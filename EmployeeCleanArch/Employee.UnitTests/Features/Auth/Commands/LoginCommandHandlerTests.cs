using Xunit;
using Moq;
using Employee.Application.Features.Auth.Commands.Login;
using Employee.Application.Common.Interfaces;
using Employee.Domain.Entities.Auth;
using Microsoft.AspNetCore.Identity;
using System.Threading;
using System.Threading.Tasks;
using Employee.Application.Common.Exceptions;
using System.Collections.Generic;
using System;

namespace Employee.UnitTests.Features.Auth.Commands
{
  public class LoginCommandHandlerTests
  {
    private readonly Mock<UserManager<ApplicationUser>> _mockUserManager;
    private readonly Mock<ITokenService> _mockTokenService;
    private readonly LoginCommandHandler _handler;

    public LoginCommandHandlerTests()
    {
      var store = new Mock<IUserStore<ApplicationUser>>();
      // Fix CS8625: Pass null! or valid objects to avoid nullable warnings
      _mockUserManager = new Mock<UserManager<ApplicationUser>>(
          store.Object, null!, null!, null!, null!, null!, null!, null!, null!);

      _mockTokenService = new Mock<ITokenService>();

      _handler = new LoginCommandHandler(_mockUserManager.Object, _mockTokenService.Object);
    }

    [Fact]
    public async Task Handle_ValidCredentials_ShouldReturnToken()
    {
      // Arrange
      var request = new LoginCommand { Username = "user1", Password = "password" };
      var user = new ApplicationUser { UserName = "user1", Email = "user1@example.com" };
      var roles = new List<string> { "Employee" };
      var token = "mock_token";
      var refreshToken = "mock_refresh_token";

      _mockUserManager.Setup(x => x.FindByNameAsync(request.Username))
          .ReturnsAsync(user);
      _mockUserManager.Setup(x => x.CheckPasswordAsync(user, request.Password))
          .ReturnsAsync(true);
      _mockUserManager.Setup(x => x.GetRolesAsync(user))
          .ReturnsAsync(roles);
      _mockUserManager.Setup(x => x.UpdateAsync(user))
          .ReturnsAsync(IdentityResult.Success);

      _mockTokenService.Setup(x => x.GenerateJwtToken(user, roles))
          .Returns(token);
      _mockTokenService.Setup(x => x.GenerateRefreshToken())
          .Returns(refreshToken);

      // Act
      var result = await _handler.Handle(request, CancellationToken.None);

      // Assert
      Assert.Equal(token, result.AccessToken);
      Assert.Equal(refreshToken, result.RefreshToken);
      // Fix prop name: Username (lowercase n)
      Assert.Equal(user.UserName, result.User.Username);
      _mockUserManager.Verify(x => x.UpdateAsync(user), Times.Once);
    }

    [Fact]
    public async Task Handle_InvalidUser_ShouldThrow()
    {
      // Arrange
      var request = new LoginCommand { Username = "unknown", Password = "password" };
      _mockUserManager.Setup(x => x.FindByNameAsync(request.Username))
          .ReturnsAsync((ApplicationUser?)null); // Explicit cast to avoid CS8600 if needed/supported
      _mockUserManager.Setup(x => x.FindByEmailAsync(request.Username))
          .ReturnsAsync((ApplicationUser?)null);

      // Act & Assert
      await Assert.ThrowsAsync<ValidationException>(() => _handler.Handle(request, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_InvalidPassword_ShouldThrow()
    {
      // Arrange
      var request = new LoginCommand { Username = "user1", Password = "wrong_password" };
      var user = new ApplicationUser { UserName = "user1" };

      _mockUserManager.Setup(x => x.FindByNameAsync(request.Username)).ReturnsAsync(user);
      _mockUserManager.Setup(x => x.CheckPasswordAsync(user, request.Password)).ReturnsAsync(false);

      // Act & Assert
      await Assert.ThrowsAsync<ValidationException>(() => _handler.Handle(request, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_LockedUser_ShouldThrow()
    {
      // Arrange
      var request = new LoginCommand { Username = "locked_user", Password = "password" };
      var user = new ApplicationUser { UserName = "locked_user", LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(10) };

      _mockUserManager.Setup(x => x.FindByNameAsync(request.Username)).ReturnsAsync(user);

      // Act & Assert
      var ex = await Assert.ThrowsAsync<ValidationException>(() => _handler.Handle(request, CancellationToken.None));
      Assert.Contains("khóa", ex.Message);
    }
  }
}
