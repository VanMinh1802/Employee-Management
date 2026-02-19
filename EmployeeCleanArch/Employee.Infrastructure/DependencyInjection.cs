using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Attendance.IService;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Common.Services;
using Employee.Application.Features.Attendance.Logic; // Import Logic Calculator
using Employee.Application.Features.Attendance.Services;
using Employee.Application.Features.HumanResource.Services;
using Employee.Application.Features.Leave.Services;
using Employee.Application.Features.Organization.Services;
using Employee.Application.Features.Payroll.Services;
using Employee.Application.Features.Recruitment.Services;
using Employee.Infrastructure.data.Configurations;
using Employee.Infrastructure.Repositories.Attendance;
using Employee.Infrastructure.Repositories.Auth;
using Employee.Infrastructure.Repositories.Common;
using Employee.Infrastructure.Repositories.HumanResource;
using Employee.Infrastructure.Repositories.Leave;
using Employee.Infrastructure.Repositories.Organization;
using Employee.Infrastructure.Repositories.Payroll;
using Employee.Infrastructure.Services;
using Employee.Infrastructure.BackgroundServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace Employee.Infrastructure
{
  public static class DependencyInjection
  {
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
      // ==========================================
      // 1. DATABASE CONFIGURATION
      // ==========================================
      MongoClassMapConfig.Configure();

      var connectionString = configuration.GetValue<string>("EmployeeDatabaseSettings:ConnectionString");
      var databaseName = configuration.GetValue<string>("EmployeeDatabaseSettings:DatabaseName");

      services.AddSingleton<IMongoClient>(sp => new MongoClient(connectionString));
      services.AddScoped<IMongoContext>(sp =>
      {
        var client = sp.GetRequiredService<IMongoClient>();
        return new Employee.Infrastructure.Persistence.MongoContext(client, databaseName ?? "EmployeeDB");
      });
      services.AddScoped<IMongoDatabase>(sp => sp.GetRequiredService<IMongoContext>().Database);
      services.AddScoped<IUnitOfWork, Employee.Infrastructure.Persistence.UnitOfWork>();

      // ==========================================
      // 1.1. REDIS CACHE CONFIGURATION
      // ==========================================
      var redisConnectionString = configuration.GetValue<string>("RedisSettings:ConnectionString");
      services.AddStackExchangeRedisCache(options =>
      {
        options.Configuration = redisConnectionString ?? "localhost:6379";
        options.InstanceName = "HRM_";
      });

      // ==========================================
      // 2. SYSTEM & AUTHENTICATION
      // ==========================================
      services.AddScoped<IAuditLogRepository, AuditLogRepository>();
      services.AddScoped<IAuditLogService, AuditLogService>();
      services.AddScoped<IDashboardService, DashboardService>();

      services.AddScoped<ISystemSettingRepository, SystemSettingRepository>();
      services.AddScoped<ISystemSettingService, SystemSettingService>();

      services.AddScoped<IPasswordHasher, PasswordHasher>();
      services.AddScoped<ITokenService, TokenService>();

      // ==========================================
      // 3. ORGANIZATION (Master Data)
      // ==========================================
      services.AddScoped<IDepartmentRepository, DepartmentRepository>();
      services.AddScoped<IDepartmentService, DepartmentService>();

      services.AddScoped<IPositionRepository, PositionRepository>();
      services.AddScoped<IPositionService, PositionService>();

      // ==========================================
      // 4. HUMAN RESOURCES (Employee & Contract)
      // ==========================================
      services.AddScoped<IEmployeeRepository, EmployeeRepository>();
      services.AddScoped<IEmployeeService, EmployeeService>();

      services.AddScoped<IContractRepository, ContractRepository>();
      services.AddScoped<IContractService, ContractService>();

      services.AddScoped<IJobVacancyRepository, JobVacancyRepository>();
      services.AddScoped<ICandidateRepository, CandidateRepository>();
      services.AddScoped<IInterviewRepository, InterviewRepository>();

      // NEW-1: Recruitment Services
      services.AddScoped<IJobVacancyService, JobVacancyService>();
      services.AddScoped<ICandidateService, CandidateService>();
      services.AddScoped<IInterviewService, InterviewService>();

      // ==========================================
      // 5. ATTENDANCE (Chấm công) - Đã Refactor
      // ==========================================
      // Repositories
      services.AddScoped<IShiftRepository, ShiftRepository>();
      services.AddScoped<IRawAttendanceLogRepository, Employee.Infrastructure.Repositories.Attendance.RawAttendanceLogRepository>();
      services.AddScoped<IAttendanceRepository, Employee.Infrastructure.Repositories.Attendance.AttendanceRepository>(); // 👈 Đã thêm cái này (Thiếu ở bản cũ)

      // Logic Calculators (Pure Logic)
      // Đăng ký Calculator với tham số Timezone (+7)
      services.AddScoped<AttendanceCalculator>(sp => new AttendanceCalculator(TimeSpan.FromHours(7)));

      // Services
      services.AddScoped<IShiftService, ShiftService>();
      services.AddScoped<IAttendanceService, AttendanceService>();
      services.AddScoped<IAttendanceProcessingService, AttendanceProcessingService>(); // Đăng ký 1 lần duy nhất

      // ==========================================
      // 6. LEAVE MANAGEMENT (Nghỉ phép)
      // ==========================================
      services.AddScoped<ILeaveTypeRepository, LeaveTypeRepository>();
      services.AddScoped<ILeaveAllocationRepository, LeaveAllocationRepository>();
      services.AddScoped<ILeaveRequestRepository, LeaveRequestRepository>();

      services.AddScoped<ILeaveTypeService, LeaveTypeService>();
      services.AddScoped<ILeaveAllocationService, LeaveAllocationService>();
      services.AddScoped<ILeaveRequestService, LeaveRequestService>();

      // ==========================================
      // 7. PAYROLL (Tính lương)
      // ==========================================
      services.AddScoped<IPayrollRepository, PayrollRepository>();
      services.AddScoped<IPayrollService, PayrollService>();
      services.AddScoped<IPayrollProcessingService, PayrollProcessingService>();

      // ==========================================
      // 7.1. BACKGROUND SERVICES
      // ==========================================
      services.AddHostedService<LeaveAccrualBackgroundService>();
      services.AddHostedService<PayrollBackgroundService>();
      services.AddHostedService<ContractExpirationBackgroundService>(); // NEW: Contract Expiration Job

      // ==========================================
      // 8. COMMON SERVICES (File, Cache, etc.)
      // ==========================================
      services.AddScoped<IFileService, FileService>();
      services.AddScoped<ICacheService, CacheService>();

      return services;
    }

    /// <summary>
    /// Register EmailService based on environment:
    /// - Development: DevEmailService (logs to console, no SMTP needed)
    /// - Production/Staging: SmtpEmailService (real SMTP sending)
    /// </summary>
    public static IServiceCollection AddEmailService(this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
    {
      if (isDevelopment)
      {
        services.AddScoped<IEmailService, DevEmailService>();
      }
      else
      {
        services.AddScoped<IEmailService, SmtpEmailService>();
      }

      return services;
    }
  }
}
