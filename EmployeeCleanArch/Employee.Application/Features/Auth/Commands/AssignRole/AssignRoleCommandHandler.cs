using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Domain.Entities.Auth;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace Employee.Application.Features.Auth.Commands.AssignRole
{
    public class AssignRoleCommandHandler : IRequestHandler<AssignRoleCommand>
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly IAuditLogService _auditService;
        private readonly IHttpContextAccessor _httpContext;

        public AssignRoleCommandHandler(
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            IAuditLogService auditService,
            IHttpContextAccessor httpContext)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _auditService = auditService;
            _httpContext = httpContext;
        }

        public async Task Handle(AssignRoleCommand request, CancellationToken cancellationToken)
        {
            // 1. Tìm User
            var user = await _userManager.FindByNameAsync(request.Username);
            if (user == null) throw new NotFoundException($"User '{request.Username}' không tồn tại");

            // 2. Kiểm tra Role có tồn tại không
            if (!await _roleManager.RoleExistsAsync(request.RoleName))
                throw new NotFoundException($"Role '{request.RoleName}' không tồn tại (Hãy tạo Role trước)");

            // 3. Lấy danh sách Role CŨ để lưu Log
            var oldRoles = await _userManager.GetRolesAsync(user);

            // Nếu user đã có role này rồi thì thôi
            if (oldRoles.Contains(request.RoleName))
                throw new ConflictException("User đã có quyền này rồi");

            // 4. Gán Role MỚI
            await _userManager.AddToRoleAsync(user, request.RoleName);

            // 5. 🔥 GHI AUDIT LOG 🔥
            var adminId = _httpContext.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "System";
            var adminName = _httpContext.HttpContext?.User?.Identity?.Name ?? "System_Admin";

            await _auditService.LogAsync(
                userId: adminId,
                userName: adminName,
                action: "ASSIGN_ROLE",
                tableName: "Users",
                recordId: user.Id.ToString(),
                oldVal: new { CurrentRoles = oldRoles },
                newVal: new { AddedRole = request.RoleName }
            );
        }
    }
}
