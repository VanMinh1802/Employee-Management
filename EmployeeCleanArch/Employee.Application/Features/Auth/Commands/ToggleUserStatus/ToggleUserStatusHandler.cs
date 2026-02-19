using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Domain.Entities.Auth;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace Employee.Application.Features.Auth.Commands.ToggleUserStatus
{
    public class ToggleUserStatusHandler : IRequestHandler<ToggleUserStatusCommand>
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAuditLogService _auditService;
        private readonly IHttpContextAccessor _httpContext;

        public ToggleUserStatusHandler(
            UserManager<ApplicationUser> userManager,
            IAuditLogService auditService,
            IHttpContextAccessor httpContext)
        {
            _userManager = userManager;
            _auditService = auditService;
            _httpContext = httpContext;
        }

        public async Task Handle(ToggleUserStatusCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByIdAsync(request.UserId);
            if (user == null) throw new NotFoundException($"User ID '{request.UserId}' not found");

            // Use Lockout to simulate Deactivation
            if (request.IsActive)
            {
                user.LockoutEnd = null;
            }
            else
            {
                user.LockoutEnd = DateTimeOffset.MaxValue;
            }

            await _userManager.UpdateAsync(user);

            var adminId = _httpContext.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "System";
            var adminName = _httpContext.HttpContext?.User?.Identity?.Name ?? "System_Admin";

            await _auditService.LogAsync(
                userId: adminId,
                userName: adminName,
                action: request.IsActive ? "ACTIVATE_USER" : "DEACTIVATE_USER",
                tableName: "Users",
                recordId: request.UserId,
                oldVal: new { IsActive = !request.IsActive },
                newVal: new { IsActive = request.IsActive }
            );
        }
    }
}
