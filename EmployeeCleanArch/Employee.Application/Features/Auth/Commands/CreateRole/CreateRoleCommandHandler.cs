using Employee.Application.Common.Exceptions;
using Employee.Domain.Entities.Auth;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Employee.Application.Features.Auth.Commands.CreateRole
{
    public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, string>
    {
        private readonly RoleManager<ApplicationRole> _roleManager;

        public CreateRoleCommandHandler(RoleManager<ApplicationRole> roleManager)
        {
            _roleManager = roleManager;
        }

        public async Task<string> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
        {
            if (await _roleManager.RoleExistsAsync(request.RoleName))
                throw new ConflictException("Role này đã tồn tại rồi");

            var role = new ApplicationRole(request.RoleName);
            await _roleManager.CreateAsync(role);
            return role.Id.ToString();
        }
    }
}
