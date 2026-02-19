using MongoDB.Driver;
using Employee.Domain.Entities.HumanResource;
using Employee.Domain.Entities.Attendance;
using Employee.Domain.Entities.Payroll;
using Employee.Domain.Entities.Leave;
using Employee.Domain.Entities.Common;

namespace Employee.Infrastructure.Data
{
    public static class MongoIndexInitializer
    {
        public static async Task CreateIndexesAsync(IMongoDatabase database)
        {
            // 1. Employees
            var employees = database.GetCollection<EmployeeEntity>("employees");
            await employees.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<EmployeeEntity>(
                    Builders<EmployeeEntity>.IndexKeys.Ascending(x => x.IsDeleted).Ascending("JobDetails.DepartmentId"),
                    new CreateIndexOptions { Background = true }),
                new CreateIndexModel<EmployeeEntity>(
                    Builders<EmployeeEntity>.IndexKeys.Ascending(x => x.IsDeleted).Ascending("JobDetails.ManagerId"),
                    new CreateIndexOptions { Background = true }),
                new CreateIndexModel<EmployeeEntity>(
                    Builders<EmployeeEntity>.IndexKeys.Ascending(x => x.EmployeeCode),
                    new CreateIndexOptions { Unique = true, Background = true })
            });

            // 2. AttendanceBuckets
            var attendance = database.GetCollection<AttendanceBucket>("attendance_buckets");
            await attendance.Indexes.CreateOneAsync(
                new CreateIndexModel<AttendanceBucket>(
                    Builders<AttendanceBucket>.IndexKeys.Ascending(x => x.EmployeeId).Ascending(x => x.Month),
                    new CreateIndexOptions { Unique = true, Background = true }));

            // 3. Payrolls
            var payrolls = database.GetCollection<PayrollEntity>("payrolls");
            await payrolls.Indexes.CreateOneAsync(
                new CreateIndexModel<PayrollEntity>(
                    Builders<PayrollEntity>.IndexKeys.Ascending(x => x.EmployeeId).Ascending(x => x.Month),
                    new CreateIndexOptions { Unique = true, Background = true }));

            // 4. LeaveRequests
            var leaveRequests = database.GetCollection<LeaveRequest>("leave_requests");
            await leaveRequests.Indexes.CreateOneAsync(
                new CreateIndexModel<LeaveRequest>(
                    Builders<LeaveRequest>.IndexKeys.Ascending(x => x.EmployeeId).Ascending(x => x.IsDeleted).Ascending(x => x.Status),
                    new CreateIndexOptions { Background = true }));

            // 5. LeaveAllocations
            var leaveAllocations = database.GetCollection<LeaveAllocation>("leave_allocations");
            await leaveAllocations.Indexes.CreateOneAsync(
                new CreateIndexModel<LeaveAllocation>(
                    Builders<LeaveAllocation>.IndexKeys.Ascending(x => x.EmployeeId).Ascending(x => x.LeaveTypeId).Ascending(x => x.Year),
                    new CreateIndexOptions { Background = true }));

            // 6. Contracts
            var contracts = database.GetCollection<ContractEntity>("contracts");
            await contracts.Indexes.CreateOneAsync(
                new CreateIndexModel<ContractEntity>(
                    Builders<ContractEntity>.IndexKeys.Ascending(x => x.EmployeeId).Ascending(x => x.IsDeleted).Ascending(x => x.Status),
                    new CreateIndexOptions { Background = true }));

            // 7. SystemSettings
            var settings = database.GetCollection<SystemSetting>("system_settings");
            await settings.Indexes.CreateOneAsync(
                new CreateIndexModel<SystemSetting>(
                    Builders<SystemSetting>.IndexKeys.Ascending(x => x.Key),
                    new CreateIndexOptions { Unique = true, Background = true }));

            // 8. AuditLogs
            var auditLogs = database.GetCollection<AuditLog>("audit_logs");
            await auditLogs.Indexes.CreateOneAsync(
                new CreateIndexModel<AuditLog>(
                    Builders<AuditLog>.IndexKeys.Descending(x => x.CreatedAt),
                    new CreateIndexOptions { Background = true }));

            // 9. Candidates
            var candidates = database.GetCollection<Candidate>("candidates");
            await candidates.Indexes.CreateOneAsync(
                new CreateIndexModel<Candidate>(
                    Builders<Candidate>.IndexKeys.Ascending(x => x.JobVacancyId),
                    new CreateIndexOptions { Background = true }));
        }
    }
}
