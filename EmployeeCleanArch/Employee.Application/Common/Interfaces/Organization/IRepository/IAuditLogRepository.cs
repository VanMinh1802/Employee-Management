using Employee.Application.Common.Models;
using Employee.Domain.Entities.Common;

namespace Employee.Application.Common.Interfaces.Organization.IRepository
{
  public interface IAuditLogRepository
  {
    Task CreateAsync(AuditLog log);
    Task<List<AuditLog>> GetLogsAsync(int limit);
    Task<(List<AuditLog> Logs, long TotalCount)> GetLogsPagedAsync(PaginationParams pagination, DateTime? start, DateTime? end, string? userId, string? actionType);
    Task ClearAllAsync();
  }
}
