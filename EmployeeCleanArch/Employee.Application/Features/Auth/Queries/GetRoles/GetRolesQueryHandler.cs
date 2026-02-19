using Employee.Domain.Entities.Auth;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Employee.Application.Features.Auth.Queries.GetRoles
{
  public class GetRolesQueryHandler : IRequestHandler<GetRolesQuery, IEnumerable<string>>
  {
    private readonly RoleManager<ApplicationRole> _roleManager;

    public GetRolesQueryHandler(RoleManager<ApplicationRole> roleManager)
    {
      _roleManager = roleManager;
    }

    public async Task<IEnumerable<string>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
    {
      var roles = await Task.Run(() => _roleManager.Roles.ToList(), cancellationToken);
      return roles
          .Select(r => r.Name ?? string.Empty)
          .Where(name => !string.IsNullOrEmpty(name))
          .ToList();
    }
  }
}
