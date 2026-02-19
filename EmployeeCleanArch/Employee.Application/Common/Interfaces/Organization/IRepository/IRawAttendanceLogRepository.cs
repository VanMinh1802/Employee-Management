using Employee.Domain.Entities.Attendance;

namespace Employee.Application.Common.Interfaces.Organization.IRepository
{
  public interface IRawAttendanceLogRepository
  {
    Task CreateAsync(RawAttendanceLog log);
    Task<List<RawAttendanceLog>> GetAndLockUnprocessedLogsAsync(int batchSize = 100);
    Task MarkAsProcessedAsync(string id);
    Task MarkAsErrorAsync(string id, string error);
    Task<RawAttendanceLog?> GetLatestLogAsync(string employeeId);
    Task ClearAllAsync();
  }
}