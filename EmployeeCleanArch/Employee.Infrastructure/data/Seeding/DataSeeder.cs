using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Models;
using Employee.Domain.Entities.Auth;
using Employee.Domain.Entities.HumanResource;
using Employee.Domain.Entities.Leave;
using Employee.Domain.Entities.Payroll;
using Employee.Domain.Entities.Organization;
using Employee.Domain.Entities.ValueObjects;
using Employee.Domain.Entities.Attendance;
using Employee.Domain.Entities.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Employee.Infrastructure.data.Seeding
{
  public static class DbSeeder
  {
    public static async Task SeedUsersAndRolesAsync(IServiceProvider serviceProvider)
    {
      Console.WriteLine("🌱 STARTING DATABASE SEEDER...");

      // 1. SERVICES
      var roleManager = serviceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
      var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
      var deptRepo = serviceProvider.GetRequiredService<IDepartmentRepository>();
      var posRepo = serviceProvider.GetRequiredService<IPositionRepository>();
      var empRepo = serviceProvider.GetRequiredService<IEmployeeRepository>();
      var contractRepo = serviceProvider.GetRequiredService<IContractRepository>();
      var leaveRepo = serviceProvider.GetRequiredService<ILeaveRequestRepository>();
      var payrollRepo = serviceProvider.GetRequiredService<IPayrollRepository>();
      var leaveTypeRepo = serviceProvider.GetRequiredService<ILeaveTypeRepository>();
      var attendanceRepo = serviceProvider.GetRequiredService<IAttendanceRepository>();
      var auditRepo = serviceProvider.GetRequiredService<IAuditLogRepository>();
      var leaveAllocRepo = serviceProvider.GetRequiredService<ILeaveAllocationRepository>();
      var shiftRepo = serviceProvider.GetRequiredService<IShiftRepository>();
      var rawAttendanceRepo = serviceProvider.GetRequiredService<IRawAttendanceLogRepository>();
      var settingRepo = serviceProvider.GetRequiredService<ISystemSettingRepository>();
      // Added recruitment repositories
      var jobRepo = serviceProvider.GetRequiredService<IJobVacancyRepository>();
      var candidateRepo = serviceProvider.GetRequiredService<ICandidateRepository>();
      var interviewRepo = serviceProvider.GetRequiredService<IInterviewRepository>();


      var pagination = new PaginationParams { PageSize = 1000 };

      // 1.5 OVERWRITE: WIPE COLLECTIONS FOR FRESH START
      Console.WriteLine("🧹 WIPING EXISTING DATA FOR OVERWRITE...");
      await auditRepo.ClearAllAsync();
      await attendanceRepo.ClearAllAsync();
      await payrollRepo.ClearAllAsync();
      await leaveRepo.ClearAllAsync();
      await contractRepo.ClearAllAsync();
      await empRepo.ClearAllAsync();
      await posRepo.ClearAllAsync();
      await deptRepo.ClearAllAsync();
      await leaveTypeRepo.ClearAllAsync();
      await leaveAllocRepo.ClearAllAsync();
      await shiftRepo.ClearAllAsync();
      await rawAttendanceRepo.ClearAllAsync();
      await jobRepo.ClearAllAsync();
      await candidateRepo.ClearAllAsync();
      await interviewRepo.ClearAllAsync();
      await settingRepo.ClearAllAsync();

      // Wipe Users (Except Roles)
      var allUsers = userManager.Users.ToList();
      foreach (var user in allUsers)
      {
        await userManager.DeleteAsync(user);
      }
      Console.WriteLine("✅ Database wiped successfully.");

      // 2. ROLES
      string[] roles = { "Admin", "HR", "Manager", "Employee" };
      foreach (var role in roles)
      {
        if (!await roleManager.RoleExistsAsync(role))
          await roleManager.CreateAsync(new ApplicationRole(role));
      }

      var adminEmail = "admin@hrm.com";
      var adminUser = await userManager.FindByEmailAsync(adminEmail);
      if (adminUser == null)
      {
        adminUser = new ApplicationUser
        {
          UserName = "admin",
          Email = adminEmail,
          FullName = "Super Administrator",
          EmailConfirmed = true
        };
        var result = await userManager.CreateAsync(adminUser, "Admin@12345");
        if (result.Succeeded)
        {
          await userManager.AddToRoleAsync(adminUser, "Admin");
          await userManager.AddToRoleAsync(adminUser, "HR");
          Console.WriteLine("✅ Created Admin User.");
        }
      }



      // 3. DEPARTMENTS (HIERARCHICAL)
      var depts = (await deptRepo.GetPagedAsync(pagination)).Items;
      if (!depts.Any())
      {
        // Root
        var hq = new Department { Name = "Headquarters", Code = "HQ", Description = "Main Office" };
        await deptRepo.CreateAsync(hq);

        // Level 1
        var it = new Department { Name = "Technology", Code = "TECH", ParentId = hq.Id };
        var hr = new Department { Name = "Human Resources", Code = "HR", ParentId = hq.Id };
        var sales = new Department { Name = "Sales & Marketing", Code = "SALES", ParentId = hq.Id };
        var finance = new Department { Name = "Finance", Code = "FIN", ParentId = hq.Id };

        await deptRepo.CreateAsync(it);
        await deptRepo.CreateAsync(hr);
        await deptRepo.CreateAsync(sales);
        await deptRepo.CreateAsync(finance);

        // Level 2 (Sub-departments)
        await deptRepo.CreateAsync(new Department { Name = "Software Development", Code = "SOFT", ParentId = it.Id });
        await deptRepo.CreateAsync(new Department { Name = "Infrastructure", Code = "INFRA", ParentId = it.Id });
        await deptRepo.CreateAsync(new Department { Name = "Recruitment", Code = "REC", ParentId = hr.Id });
        await deptRepo.CreateAsync(new Department { Name = "Operations", Code = "OPS", ParentId = hr.Id });
        await deptRepo.CreateAsync(new Department { Name = "B2B Sales", Code = "B2B", ParentId = sales.Id });
        await deptRepo.CreateAsync(new Department { Name = "Digital Marketing", Code = "MKT", ParentId = sales.Id });

        Console.WriteLine("✅ Created Hierarchical Departments.");
        depts = (await deptRepo.GetPagedAsync(pagination)).Items;
      }

      // 4. POSITIONS (HIERARCHICAL)
      var positions = (await posRepo.GetPagedAsync(pagination)).Items;
      if (!positions.Any())
      {
        // C-Level
        var ceo = new Position { Title = "Chief Executive Officer", Code = "CEO", SalaryRange = new SalaryRange { Min = 80000000, Max = 150000000 } };
        await posRepo.CreateAsync(ceo);

        // Directors
        var cto = new Position { Title = "Chief Technology Officer", Code = "CTO", ParentId = ceo.Id, SalaryRange = new SalaryRange { Min = 60000000, Max = 100000000 } };
        var cfo = new Position { Title = "Chief Financial Officer", Code = "CFO", ParentId = ceo.Id, SalaryRange = new SalaryRange { Min = 60000000, Max = 100000000 } };
        var chro = new Position { Title = "Chief HR Officer", Code = "CHRO", ParentId = ceo.Id, SalaryRange = new SalaryRange { Min = 50000000, Max = 90000000 } };

        await posRepo.CreateAsync(cto);
        await posRepo.CreateAsync(cfo);
        await posRepo.CreateAsync(chro);

        // Managers
        var engMgr = new Position { Title = "Engineering Manager", Code = "ENG-MGR", ParentId = cto.Id, SalaryRange = new SalaryRange { Min = 40000000, Max = 70000000 } };
        var hrMgr = new Position { Title = "HR Manager", Code = "HR-MGR", ParentId = chro.Id, SalaryRange = new SalaryRange { Min = 30000000, Max = 50000000 } };
        var salesMgr = new Position { Title = "Sales Manager", Code = "SALE-MGR", ParentId = ceo.Id, SalaryRange = new SalaryRange { Min = 30000000, Max = 60000000 } };

        await posRepo.CreateAsync(engMgr);
        await posRepo.CreateAsync(hrMgr);
        await posRepo.CreateAsync(salesMgr);

        // Team Leads
        var techLead = new Position { Title = "Tech Lead", Code = "TECH-LEAD", ParentId = engMgr.Id, SalaryRange = new SalaryRange { Min = 30000000, Max = 50000000 } };
        await posRepo.CreateAsync(techLead);

        // Staff
        await posRepo.CreateAsync(new Position { Title = "Senior Developer", Code = "SEN-DEV", ParentId = techLead.Id, SalaryRange = new SalaryRange { Min = 25000000, Max = 45000000 } });
        await posRepo.CreateAsync(new Position { Title = "Junior Developer", Code = "JUN-DEV", ParentId = techLead.Id, SalaryRange = new SalaryRange { Min = 10000000, Max = 20000000 } });
        await posRepo.CreateAsync(new Position { Title = "HR Specialist", Code = "HR-SPEC", ParentId = hrMgr.Id, SalaryRange = new SalaryRange { Min = 12000000, Max = 20000000 } });
        await posRepo.CreateAsync(new Position { Title = "Sales Executive", Code = "SALE-EXEC", ParentId = salesMgr.Id, SalaryRange = new SalaryRange { Min = 10000000, Max = 30000000 } });
        await posRepo.CreateAsync(new Position { Title = "Accountant", Code = "ACC", ParentId = cfo.Id, SalaryRange = new SalaryRange { Min = 15000000, Max = 25000000 } });

        Console.WriteLine("✅ Created Hierarchical Positions.");
        positions = (await posRepo.GetPagedAsync(pagination)).Items;
      }

      Console.WriteLine("🔍 Looking up specialized positions...");
      var ceoPos = positions.First(p => p.Code == "CEO");
      var ctoPos = positions.First(p => p.Code == "CTO");
      var engMgrPos = positions.First(p => p.Code == "ENG-MGR");
      var techLeadPos = positions.First(p => p.Code == "TECH-LEAD");
      var senDevPos = positions.First(p => p.Code == "SEN-DEV");
      var junDevPos = positions.First(p => p.Code == "JUN-DEV");
      Console.WriteLine("✅ Specialized positions cached.");

      // 5. EMPLOYEES (GENERATION)
      // Check if we need to seed
      var existingEmps = (await empRepo.GetPagedAsync(pagination)).Items;
      if (existingEmps.Count <= 1) // Only Admin or none
      {
        var random = new Random();
        var firstNames = new[] { "Nguyen", "Tran", "Le", "Pham", "Hoang", "Huynh", "Phan", "Vu", "Vo", "Dang", "Bui", "Do", "Ho", "Ngo", "Duong", "Ly" };
        var midNames = new[] { "Van", "Thi", "Minh", "Huu", "Duc", "Thanh", "Quoc", "Hoang", "Ngoc", "Quang", "Tuan", "Anh", "My", "Bao" };
        var lastNames = new[] { "An", "Binh", "Cuong", "Dung", "Em", "Giang", "Huy", "Hung", "Khanh", "Linh", "Minh", "Nam", "Ngan", "Phuc", "Quan", "Son", "Thao", "Thuy", "Tuan", "Uy", "Vinh", "Yen" };

        var generatedEmps = new List<EmployeeEntity>();

        Console.WriteLine("🚀 Generating CEO...");
        var ceoEmp = CreateEmployee("CEO001", "Chief Executive Officer", "ceo@hrm.com", depts.First(d => d.Code == "HQ").Id, ceoPos.Id, null, new DateTime(2020, 1, 1));
        await empRepo.CreateAsync(ceoEmp);
        generatedEmps.Add(ceoEmp);
        await CreateUserForEmployee(userManager, ceoEmp.Email, "User@12345", "Admin", ceoEmp.Id);

        // Link the main admin account to CEO as well
        var adminUserObj = await userManager.FindByEmailAsync("admin@hrm.com");
        if (adminUserObj != null)
        {
          adminUserObj.EmployeeId = ceoEmp.Id;
          await userManager.UpdateAsync(adminUserObj);
        }

        // 5.2 Create CTO (Reports to CEO)
        var ctoEmp = CreateEmployee("CTO001", "Chief Technology Officer", "cto@hrm.com", depts.First(d => d.Code == "TECH").Id, ctoPos.Id, ceoEmp.Id, new DateTime(2020, 2, 1));
        await empRepo.CreateAsync(ctoEmp);
        generatedEmps.Add(ctoEmp);
        await CreateUserForEmployee(userManager, ctoEmp.Email, "User@12345", "Manager", ctoEmp.Id);

        // 5.3 Create Engineering Manager (Reports to CTO)
        var engMgrEmp = CreateEmployee("MGR001", "Engineering Manager", "eng.mgr@hrm.com", depts.First(d => d.Code == "SOFT").Id, engMgrPos.Id, ctoEmp.Id, new DateTime(2021, 1, 15));
        await empRepo.CreateAsync(engMgrEmp);
        generatedEmps.Add(engMgrEmp);
        await CreateUserForEmployee(userManager, engMgrEmp.Email, "User@12345", "Manager", engMgrEmp.Id);

        // 5.4 Create Tech Leads (Report to Eng Mgr)
        for (int i = 1; i <= 3; i++)
        {
          var lead = CreateEmployee($"LEAD{i:00}", $"{GetRandomName(firstNames, midNames, lastNames)}", $"lead{i}@hrm.com", depts.First(d => d.Code == "SOFT").Id, techLeadPos.Id, engMgrEmp.Id, DateTime.UtcNow.AddMonths(-random.Next(12, 36)));
          await empRepo.CreateAsync(lead);
          generatedEmps.Add(lead);
          await CreateUserForEmployee(userManager, lead.Email, "User@12345", "Employee", lead.Id);

          // 5.5 Create Developers (Report to this Lead)
          int devCount = random.Next(3, 7);
          for (int j = 1; j <= devCount; j++)
          {
            var isSenior = random.NextDouble() > 0.6;
            var pos = isSenior ? senDevPos : junDevPos;
            var devCode = isSenior ? $"SEN{i}{j}" : $"JUN{i}{j}";
            var joinDate = DateTime.UtcNow.AddMonths(-random.Next(1, 24));

            var dev = CreateEmployee(devCode, GetRandomName(firstNames, midNames, lastNames), $"{devCode.ToLower()}@hrm.com", depts.First(d => d.Code == "SOFT").Id, pos.Id, lead.Id, joinDate);

            await empRepo.CreateAsync(dev);
            generatedEmps.Add(dev);
            await CreateUserForEmployee(userManager, dev.Email, "User@12345", "Employee", dev.Id);
          }
        }

        // 5.6 Create other random employees for other departments (Flattening for brevity)
        var otherDepts = depts.Where(d => d.Code != "HQ" && d.Code != "TECH" && d.Code != "SOFT").ToList();
        var otherPositions = positions.Where(p => p.Code != "CEO" && p.Code != "CTO" && !p.Code.Contains("DEV")).ToList();

        for (int i = 0; i < 20; i++)
        {
          var dept = otherDepts[random.Next(otherDepts.Count)];
          var pos = otherPositions[random.Next(otherPositions.Count)];
          var code = $"STAFF{i:000}";
          var name = GetRandomName(firstNames, midNames, lastNames);

          // Simple manager assignment: assign to CEO for now to ensure connectivity, or random existing manager
          // For better hierarchy, we should have created their specific managers, but keeping it simple for "Staff"
          var staff = CreateEmployee(code, name, $"staff{i}@hrm.com", dept.Id, pos.Id, ceoEmp.Id, DateTime.UtcNow.AddMonths(-random.Next(1, 48)));

          await empRepo.CreateAsync(staff);
          generatedEmps.Add(staff);
          await CreateUserForEmployee(userManager, staff.Email, "User@12345", "Employee", staff.Id);
        }

        Console.WriteLine($"✅ Generated {generatedEmps.Count} Employees with Hierarchy.");

        // Refetch for next steps
        var allEmps = (await empRepo.GetPagedAsync(pagination)).Items;

        // 6. CONTRACTS
        try { await GenerateContracts(contractRepo, allEmps); }
        catch (Exception ex) { Console.WriteLine($"❌ Error seeding contracts: {ex.Message}"); }

        // 7. LEAVE TYPES & REQUESTS
        try { await GenerateLeaves(leaveTypeRepo, leaveRepo, allEmps); }
        catch (Exception ex) { Console.WriteLine($"❌ Error seeding leaves: {ex.Message}"); }

        // 7.1 LEAVE ALLOCATIONS
        try { await GenerateLeaveAllocations(leaveAllocRepo, leaveTypeRepo, allEmps); }
        catch (Exception ex) { Console.WriteLine($"❌ Error seeding leave allocations: {ex.Message}"); }

        // 8. SHIFTS
        try { await GenerateShifts(shiftRepo); }
        catch (Exception ex) { Console.WriteLine($"❌ Error seeding shifts: {ex.Message}"); }

        // 9. ATTENDANCE
        try { await GenerateAttendance(attendanceRepo, allEmps); }
        catch (Exception ex) { Console.WriteLine($"❌ Error seeding attendance: {ex.Message}"); }

        // 10. PAYROLL
        try { await GeneratePayroll(payrollRepo, allEmps); }
        catch (Exception ex) { Console.WriteLine($"❌ Error seeding payroll: {ex.Message}"); }

        // 11. SYSTEM SETTINGS
        try { await GenerateSystemSettings(settingRepo); }
        catch (Exception ex) { Console.WriteLine($"❌ Error seeding settings: {ex.Message}"); }

        // 12. RECRUITMENT
        try { await GenerateRecruitment(jobRepo, candidateRepo, interviewRepo, allEmps); }
        catch (Exception ex) { Console.WriteLine($"❌ Error seeding recruitment: {ex.Message}"); }
      }

      // 10. AUDIT LOGS (Re-connecting to existing code)
      var auditLogs = await auditRepo.GetLogsAsync(10);
      if (!auditLogs.Any())
      {
        await auditRepo.CreateAsync(new AuditLog
        {
          UserId = adminUser.Id.ToString(),
          UserName = adminUser.FullName,
          Action = "System Setup",
          TableName = "Internal",
          RecordId = "SYS-001",
          NewValues = "Initial database seeding completed successfully."
        });
        await auditRepo.CreateAsync(new AuditLog
        {
          UserId = adminUser.Id.ToString(),
          UserName = adminUser.FullName,
          Action = "Login",
          TableName = "Users",
          RecordId = adminUser.Id.ToString(),
          NewValues = "Admin logged in for system verification."
        });
        Console.WriteLine("✅ Created initial Audit Logs.");
      }

      Console.WriteLine("🎉 DATABASE SEEDER FINISHED SUCCESSFULLY!");
    }

    // --- HELPER METHODS ---

    private static string GetRandomName(string[] first, string[] mid, string[] last)
    {
      var r = new Random();
      return $"{first[r.Next(first.Length)]} {mid[r.Next(mid.Length)]} {last[r.Next(last.Length)]}";
    }

    private static EmployeeEntity CreateEmployee(string code, string name, string email, string deptId, string posId, string? managerId, DateTime joinDate)
    {
      var r = new Random();
      return new EmployeeEntity
      {
        EmployeeCode = code,
        FullName = name,
        Email = email,
        PersonalInfo = new PersonalInfo
        {
          Phone = $"090{r.Next(1000000, 9999999)}",
          Address = "TP.HCM",
          Gender = r.NextDouble() > 0.5 ? "Male" : "Female",
          Dob = new DateTime(r.Next(1980, 2000), r.Next(1, 13), r.Next(1, 28)),
          IdentityCard = r.Next(100000000, 999999999).ToString(),
          City = "Ho Chi Minh",
          Country = "Vietnam"
        },
        JobDetails = new JobDetails
        {
          DepartmentId = deptId,
          PositionId = posId,
          ManagerId = managerId ?? string.Empty,
          JoinDate = joinDate,
          Status = "Official"
        },
        BankDetails = new BankDetails
        {
          BankName = "Vietcombank",
          AccountNumber = r.Next(100000000, 999999999).ToString()
        }
      };
    }

    private static async Task CreateUserForEmployee(UserManager<ApplicationUser> userManager, string email, string password, string role, string employeeId)
    {
      if (await userManager.FindByEmailAsync(email) == null)
      {
        var user = new ApplicationUser { UserName = email, Email = email, FullName = email, EmailConfirmed = true, EmployeeId = employeeId };
        var res = await userManager.CreateAsync(user, password);
        if (res.Succeeded) await userManager.AddToRoleAsync(user, role);
      }
    }

    private static async Task GenerateContracts(IContractRepository repo, List<EmployeeEntity> emps)
    {
      foreach (var emp in emps)
      {
        await repo.CreateAsync(new ContractEntity
        {
          ContractCode = $"HD-{emp.EmployeeCode}",
          EmployeeId = emp.Id,
          Type = "Indefinite",
          StartDate = emp.JobDetails.JoinDate,
          Status = "Active",
          Salary = new SalaryComponents { BasicSalary = 15000000 + new Random().Next(0, 50) * 1000000 }
        });
      }
      Console.WriteLine("✅ Generated Contracts.");
    }

    private static async Task GenerateLeaves(ILeaveTypeRepository typeRepo, ILeaveRequestRepository leaveRepo, List<EmployeeEntity> emps)
    {
      var types = (await typeRepo.GetPagedAsync(new PaginationParams())).Items;
      if (!types.Any())
      {
        await typeRepo.CreateAsync(new LeaveType { Name = "Annual Leave", DefaultDaysPerYear = 12, IsAccrual = true });
        await typeRepo.CreateAsync(new LeaveType { Name = "Sick Leave", DefaultDaysPerYear = 10 });
        types = (await typeRepo.GetPagedAsync(new PaginationParams())).Items;
      }

      var r = new Random();
      foreach (var emp in emps)
      {
        if (r.NextDouble() > 0.7) // 30% chance to have leave
        {
          await leaveRepo.CreateAsync(new LeaveRequest
          {
            EmployeeId = emp.Id,
            LeaveType = types.Any() ? types[r.Next(types.Count)].Id : "Annual Leave", // Using ID for standardization
            FromDate = DateTime.UtcNow.AddDays(r.Next(1, 30)),
            ToDate = DateTime.UtcNow.AddDays(r.Next(31, 35)),
            Status = r.NextDouble() > 0.5 ? "Approved" : "Pending",
            Reason = "Relaxation"
          });
        }
      }
      Console.WriteLine("✅ Generated Leave Requests.");
    }

    private static async Task GenerateAttendance(IAttendanceRepository repo, List<EmployeeEntity> emps)
    {
      var currentMonth = DateTime.UtcNow.ToString("MM-yyyy");
      var r = new Random();

      foreach (var emp in emps)
      {
        var bucket = new AttendanceBucket { EmployeeId = emp.Id, Month = currentMonth };
        int today = DateTime.UtcNow.Day;

        for (int d = 1; d <= today; d++)
        {
          var date = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, d);
          if (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday) continue;

          var log = new DailyLog { Date = date };
          double luck = r.NextDouble();

          if (luck > 0.95) // 5% Absent
          {
            log.Status = "Absent";
            log.WorkingHours = 0;
          }
          else
          {
            var ci = date.AddHours(8).AddMinutes(r.Next(-15, 45));
            var co = date.AddHours(17).AddMinutes(r.Next(-15, 120));

            log.CheckIn = ci;
            log.CheckOut = co;
            log.WorkingHours = Math.Round((co - ci).TotalHours - 1, 1);
            if (log.WorkingHours < 0) log.WorkingHours = 0;

            log.Status = ci.TimeOfDay > new TimeSpan(8, 15, 0) ? "Late" : "Present";
          }
          bucket.DailyLogs.Add(log);
        }
        await repo.CreateAsync(bucket);
      }
      Console.WriteLine("✅ Generated Attendance Logs.");
    }

    private static async Task GeneratePayroll(IPayrollRepository repo, List<EmployeeEntity> emps)
    {
      foreach (var emp in emps.Take(10))
      {
        await repo.CreateAsync(new PayrollEntity
        {
          EmployeeId = emp.Id,
          Month = DateTime.UtcNow.AddMonths(-1).ToString("MM-yyyy"),
          BaseSalary = 1000,
          FinalNetSalary = 900,
          Status = "Paid"
        });
      }
      Console.WriteLine("✅ Generated Payroll.");
    }

    private static async Task GenerateShifts(IShiftRepository repo)
    {
      var shifts = (await repo.GetPagedAsync(new PaginationParams())).Items;
      if (shifts.Any()) return;

      var list = new List<Shift>
      {
        new Shift
        {
          Code = "S01",
          Name = "Ca Hành Chính",
          StartTime = new TimeSpan(8, 0, 0),
          EndTime = new TimeSpan(17, 0, 0),
          BreakStartTime = new TimeSpan(12, 0, 0),
          BreakEndTime = new TimeSpan(13, 0, 0),
          GracePeriodMinutes = 15,
          StandardWorkingHours = 8,
          Description = "Giờ hành chính tiêu chuẩn"
        },
        new Shift
        {
          Code = "S02",
          Name = "Ca Sáng",
          StartTime = new TimeSpan(6, 0, 0),
          EndTime = new TimeSpan(14, 0, 0),
          BreakStartTime = new TimeSpan(10, 0, 0),
          BreakEndTime = new TimeSpan(10, 30, 0),
          GracePeriodMinutes = 10,
          StandardWorkingHours = 7.5,
          Description = "Công nhân ca sáng"
        },
        new Shift
        {
          Code = "S03",
          Name = "Ca Chiều",
          StartTime = new TimeSpan(14, 0, 0),
          EndTime = new TimeSpan(22, 0, 0),
          BreakStartTime = new TimeSpan(18, 0, 0),
          BreakEndTime = new TimeSpan(18, 30, 0),
          GracePeriodMinutes = 10,
          StandardWorkingHours = 7.5,
          Description = "Công nhân ca chiều"
        }
      };

      foreach (var s in list) await repo.CreateAsync(s);
      Console.WriteLine("✅ Generated Shifts.");
    }

    private static async Task GenerateLeaveAllocations(ILeaveAllocationRepository allocRepo, ILeaveTypeRepository typeRepo, List<EmployeeEntity> emps)
    {
      var types = (await typeRepo.GetPagedAsync(new PaginationParams())).Items;
      var currentYear = DateTime.UtcNow.Year.ToString();

      foreach (var emp in emps)
      {
        foreach (var type in types)
        {
          var exists = await allocRepo.GetByEmployeeAndTypeAsync(emp.Id, type.Id, currentYear);
          if (exists == null)
          {
            var alloc = new LeaveAllocation
            {
              EmployeeId = emp.Id,
              LeaveTypeId = type.Id,
              Year = currentYear,
              NumberOfDays = type.IsAccrual ? 0 : type.DefaultDaysPerYear,
              UsedDays = 0,
              AccruedDays = type.IsAccrual ? 1 : 0 // Simulate 1 month accrual
            };

            await allocRepo.CreateAsync(alloc);
          }
        }
      }
      Console.WriteLine("✅ Generated Leave Allocations.");
    }

    private static async Task GenerateSystemSettings(ISystemSettingRepository repo)
    {
      var settings = new List<SystemSetting>
      {
          new() { Key = "BHXH_RATE", Value = "0.08", Group = "Payroll", Description = "Bảo hiểm xã hội (8%)" },
          new() { Key = "BHYT_RATE", Value = "0.015", Group = "Payroll", Description = "Bảo hiểm y tế (1.5%)" },
          new() { Key = "BHTN_RATE", Value = "0.01", Group = "Payroll", Description = "Bảo hiểm thất nghiệp (1%)" },
          new() { Key = "INSURANCE_SALARY_CAP", Value = "36000000", Group = "Payroll", Description = "Trần đóng bảo hiểm" },
          new() { Key = "PERSONAL_DEDUCTION", Value = "11000000", Group = "Tax", Description = "Giảm trừ gia cảnh bản thân" },
          new() { Key = "DEPENDENT_DEDUCTION", Value = "4400000", Group = "Tax", Description = "Giảm trừ người phụ thuộc" },
          new() { Key = "STANDARD_WORKING_DAYS", Value = "26", Group = "Payroll", Description = "Số ngày công chuẩn trong tháng" },
          new() { Key = "OT_RATE_NORMAL", Value = "1.5", Group = "Attendance", Description = "Hệ số tăng ca ngày thường" },
          new() { Key = "OT_THRESHOLD_MINUTES", Value = "15", Group = "Attendance", Description = "Số phút tối thiểu để tính OT" }
      };

      foreach (var s in settings)
      {
        await repo.CreateAsync(s);
      }
      Console.WriteLine("✅ Generated System Settings.");
    }

    private static async Task GenerateRecruitment(IJobVacancyRepository jobRepo, ICandidateRepository candidateRepo, IInterviewRepository interviewRepo, List<EmployeeEntity> emps)
    {
      // 1. Job Vacancies
      var vacancies = new List<JobVacancy>
      {
          new() { Title = "Senior .NET Developer", Vacancies = 2, Status = "Open", ExpiredDate = DateTime.UtcNow.AddDays(30) },
          new() { Title = "UI/UX Designer", Vacancies = 1, Status = "Open", ExpiredDate = DateTime.UtcNow.AddDays(15) },
          new() { Title = "Project Manager", Vacancies = 1, Status = "Closed", ExpiredDate = DateTime.UtcNow.AddDays(-1) }
      };
      foreach (var v in vacancies) await jobRepo.CreateAsync(v);

      // 2. Candidates
      var v1 = vacancies[0];
      var v2 = vacancies[1];
      var candidates = new List<Candidate>
      {
          new() { FullName = "Nguyen Van A", Email = "a@gmail.com", JobVacancyId = v1.Id, Status = "Interviewing", AppliedDate = DateTime.UtcNow.AddDays(-5) },
          new() { FullName = "Tran Thi B", Email = "b@gmail.com", JobVacancyId = v1.Id, Status = "Applied", AppliedDate = DateTime.UtcNow.AddDays(-2) },
          new() { FullName = "Le Van C", Email = "c@gmail.com", JobVacancyId = v2.Id, Status = "Interviewing", AppliedDate = DateTime.UtcNow.AddDays(-3) }
      };
      foreach (var c in candidates) await candidateRepo.CreateAsync(c);

      // 3. Interviews
      var interviewer = emps.FirstOrDefault(e => e.FullName.Contains("Admin")) ?? emps.First();
      var interviews = new List<Interview>
      {
          new() { CandidateId = candidates[0].Id, InterviewerId = interviewer.Id, ScheduledTime = DateTime.UtcNow.AddHours(2), DurationMinutes = 45, Status = "Scheduled" },
          new() { CandidateId = candidates[2].Id, InterviewerId = interviewer.Id, ScheduledTime = DateTime.UtcNow.AddDays(1).AddHours(10), DurationMinutes = 60, Status = "Scheduled" }
      };
      foreach (var i in interviews) await interviewRepo.CreateAsync(i);

      Console.WriteLine("✅ Generated Recruitment Data.");
    }
  }
}

