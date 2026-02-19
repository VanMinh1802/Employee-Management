using Employee.Domain.Entities.Attendance;
using Employee.Application.Common.Models;

namespace Employee.Application.Common.Interfaces.Organization.IRepository
{
  public interface IAttendanceRepository
  {
    Task<AttendanceBucket?> GetByEmployeeAndMonthAsync(string employeeId, string month);
    Task CreateAsync(AttendanceBucket bucket);
    Task UpdateAsync(string id, AttendanceBucket bucket);

    // 4. Lấy danh sách bucket cho 1 tháng (để xử lý chốt công)
    Task<IEnumerable<AttendanceBucket>> GetByMonthAsync(string month);
    Task<IEnumerable<AttendanceBucket>> GetByMonthsAsync(IEnumerable<string> months);

    Task DeleteAsync(string id);
    Task ClearAllAsync();
    Task DeleteByEmployeeIdAsync(string employeeId); // IMP-3
  }
}
