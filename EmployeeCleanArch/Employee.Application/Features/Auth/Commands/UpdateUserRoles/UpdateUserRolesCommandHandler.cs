using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Domain.Entities.Auth;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace Employee.Application.Features.Auth.Commands.UpdateUserRoles
{
    public class UpdateUserRolesCommandHandler : IRequestHandler<UpdateUserRolesCommand>
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAuditLogService _auditService;
        private readonly IHttpContextAccessor _httpContext;

        public UpdateUserRolesCommandHandler(
            UserManager<ApplicationUser> userManager,
            IAuditLogService auditService,
            IHttpContextAccessor httpContext)
        {
            _userManager = userManager;
            _auditService = auditService;
            _httpContext = httpContext;
        }

        public async Task Handle(UpdateUserRolesCommand request, CancellationToken cancellationToken)
        {
            // 1. Tìm User
            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null) throw new NotFoundException($"User ID '{request.UserId}' không tồn tại");

            // 2. Lấy danh sách Role hiện tại
            var currentRoles = await _userManager.GetRolesAsync(user);

            // 3. Tính toán thêm/bớt
            var rolesToAdd = request.RoleNames.Except(currentRoles).ToList();
            var rolesToRemove = currentRoles.Except(request.RoleNames).ToList();

            // 4. Update
            if (rolesToAdd.Any()) await _userManager.AddToRolesAsync(user, rolesToAdd);
            if (rolesToRemove.Any()) await _userManager.RemoveFromRolesAsync(user, rolesToRemove);

            // 5. Audit Log (chỉ ghi nếu có thay đổi)
            if (rolesToAdd.Any() || rolesToRemove.Any())
            {
                var adminId = _httpContext.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "System";
                var adminName = _httpContext.HttpContext?.User?.Identity?.Name ?? "System_Admin";

                await _auditService.LogAsync(
                    userId: adminId,
                    userName: adminName,
                    action: "SYNC_ROLES",
                    tableName: "Users",
                    recordId: request.UserId,
                    oldVal: new { Roles = currentRoles },
                    newVal: new { Roles = request.RoleNames }
                );
            }
        }
    }
}
