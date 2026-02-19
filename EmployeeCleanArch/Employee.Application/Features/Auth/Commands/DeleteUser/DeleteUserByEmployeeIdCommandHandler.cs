using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Domain.Entities.Auth;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace Employee.Application.Features.Auth.Commands.DeleteUser
{
    public class DeleteUserByEmployeeIdCommandHandler : IRequestHandler<DeleteUserByEmployeeIdCommand>
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAuditLogService _auditService;
        private readonly IHttpContextAccessor _httpContext;

        public DeleteUserByEmployeeIdCommandHandler(
            UserManager<ApplicationUser> userManager,
            IAuditLogService auditService,
            IHttpContextAccessor httpContext)
        {
            _userManager = userManager;
            _auditService = auditService;
            _httpContext = httpContext;
        }

        public async Task Handle(DeleteUserByEmployeeIdCommand request, CancellationToken cancellationToken)
        {
            // 1. Tìm user có EmployeeId tương ứng
            var users = _userManager.Users.Where(u => u.EmployeeId == request.EmployeeId).ToList();

            if (!users.Any()) return;

            var adminId = _httpContext.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "System";
            var adminName = _httpContext.HttpContext?.User?.Identity?.Name ?? "System_Admin";

            foreach (var user in users)
            {
                // 2. Chuyển sang Vô hiệu hóa (Soft Delete cho User)
                var result = await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);

                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new Exception($"Không thể vô hiệu hóa User '{user.UserName}': {errors}");
                }

                // 3. Log
                await _auditService.LogAsync(
                    userId: adminId,
                    userName: adminName,
                    action: "DEACTIVATE_USER_ON_DELETE",
                    tableName: "Users",
                    recordId: user.Id.ToString(),
                    oldVal: new { Username = user.UserName, EmpId = request.EmployeeId, Status = "Active" },
                    newVal: new { Status = "Deactivated (Locked Out)" }
                );
            }
        }
    }
}
