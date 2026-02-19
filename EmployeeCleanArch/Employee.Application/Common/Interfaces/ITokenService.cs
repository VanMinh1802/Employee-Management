using Employee.Domain.Entities.Auth;
using System.Security.Claims;

namespace Employee.Application.Common.Interfaces
{
  public interface ITokenService
  {
    string GenerateJwtToken(ApplicationUser user, IList<string> roles);
    string GenerateRefreshToken(); // NEW-2
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token); // NEW-2
  }
}