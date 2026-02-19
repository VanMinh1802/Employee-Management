using Employee.Application.Common.Models;
using Employee.Application.Features.Auth.Dtos;
using Employee.Application.Features.Auth.Mappers;
using Employee.Domain.Entities.Auth;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Employee.Application.Features.Auth.Queries.GetUsers
{
  public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, PagedResult<UserDto>>
  {
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;

    public GetUsersQueryHandler(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager)
    {
      _userManager = userManager;
      _roleManager = roleManager;
    }

    public async Task<PagedResult<UserDto>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
      var pagination = request.Pagination;
      var pageNumber = pagination.PageNumber ?? 1;
      var pageSize = pagination.PageSize ?? 20;

      // 1. Get queryable users
      var query = _userManager.Users;

      // 2. Apply search filter
      if (!string.IsNullOrWhiteSpace(pagination.SearchTerm))
      {
        var searchTerm = pagination.SearchTerm.ToLower();
        query = query.Where(u =>
            (u.UserName != null && u.UserName.ToLower().Contains(searchTerm)) ||
            (u.Email != null && u.Email.ToLower().Contains(searchTerm)));
      }

      // 3. Get total count
      var totalCount = await Task.Run(() => query.Count(), cancellationToken);

      // 4. Apply pagination
      var users = await Task.Run(() => query
          .Skip((pageNumber - 1) * pageSize)
          .Take(pageSize)
          .ToList(), cancellationToken);

      // 4. Get all roles for mapping
      var roles = await Task.Run(() => _roleManager.Roles.ToList(), cancellationToken);
      var roleDict = roles.ToDictionary(r => r.Id, r => r.Name ?? "Unknown");

      var userDtos = new List<UserDto>();

      foreach (var user in users)
      {
        var userRoleNames = user.Roles
            .Select(roleId => roleDict.TryGetValue(roleId, out var name) ? name : "Unknown")
            .ToList();

        userDtos.Add(user.ToDto(userRoleNames));
      }

      return new PagedResult<UserDto>
      {
        Items = userDtos,
        TotalCount = totalCount,
        PageNumber = pageNumber,
        PageSize = pageSize
      };
    }
  }
}
