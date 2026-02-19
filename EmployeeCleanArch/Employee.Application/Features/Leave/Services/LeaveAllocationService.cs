using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Domain.Entities.Leave;

using Employee.Application.Features.Leave.Dtos;
using Employee.Application.Features.Leave.Mappers;

using Employee.Application.Common.Models;

namespace Employee.Application.Features.Leave.Services
{
  public class LeaveAllocationService : ILeaveAllocationService
  {
    private readonly ILeaveAllocationRepository _allocationRepo;
    private readonly ILeaveTypeRepository _leaveTypeRepo;
    private readonly IEmployeeRepository _employeeRepo;

    public LeaveAllocationService(
        ILeaveAllocationRepository allocationRepo,
        ILeaveTypeRepository leaveTypeRepo,
        IEmployeeRepository employeeRepo)
    {
      _allocationRepo = allocationRepo;
      _leaveTypeRepo = leaveTypeRepo;
      _employeeRepo = employeeRepo;
    }

    public async Task<IEnumerable<LeaveAllocationDto>> GetBalanceByEmployeeIdAsync(string employeeId)
    {
      var allocations = await _allocationRepo.GetByEmployeeIdAsync(employeeId);
      var leaveTypesPaged = await _leaveTypeRepo.GetPagedAsync(new PaginationParams { PageSize = 100 });
      var leaveTypes = leaveTypesPaged.Items;
      var typeMap = leaveTypes.GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.First().Name);

      // Fetch Employee Info
      var employees = await _employeeRepo.GetLookupAsync(employeeId, 1);
      var empName = employees.Any() ? employees.First().Label : "Unknown";
      var empCode = (employees.Any() ? employees.First().SecondaryLabel : null) ?? "Unknown";

      return allocations.Select(a =>
      {
        var typeName = typeMap.ContainsKey(a.LeaveTypeId) ? typeMap[a.LeaveTypeId] : "Unknown";
        return a.ToDto(typeName, empName, empCode);
      });
    }

    public async Task<PagedResult<LeaveAllocationDto>> GetAllAllocationsAsync(PaginationParams pagination, string? keyword = null)
    {
      List<string>? employeeIds = null;

      // 0. Keyword Search (Two-step filter)
      if (!string.IsNullOrWhiteSpace(keyword))
      {
        // Step 1: Find Employee IDs matching the name/code
        var employees = await _employeeRepo.GetLookupAsync(keyword, 100); // Limit 100 matches
        if (!employees.Any())
        {
          // No employees found matching the keyword -> return empty result immediately
          return new PagedResult<LeaveAllocationDto>
          {
            Items = new List<LeaveAllocationDto>(),
            TotalCount = 0,
            PageNumber = pagination.PageNumber ?? 1,
            PageSize = pagination.PageSize ?? 10
          };
        }
        employeeIds = employees.Select(x => x.Id).ToList();
      }

      // 1. Get paged allocations (filtered by IDs if provided)
      var pagedAllocations = await _allocationRepo.GetPagedAsync(pagination, employeeIds);

      // 2. Load dependencies for mapping (LeaveTypes)
      var leaveTypesPaged = await _leaveTypeRepo.GetPagedAsync(new PaginationParams { PageSize = 100 });
      var typeMap = leaveTypesPaged.Items.GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.First().Name);

      // 3. Load Employee Names
      var uniqueEmployeeIds = pagedAllocations.Items.Select(x => x.EmployeeId).Distinct().ToList();
      var empNames = await _employeeRepo.GetNamesByIdsAsync(uniqueEmployeeIds);

      // 4. Map to DTO
      var dtos = pagedAllocations.Items.Select(a =>
      {
        var typeName = typeMap.ContainsKey(a.LeaveTypeId) ? typeMap[a.LeaveTypeId] : "Unknown";
        var empName = empNames.ContainsKey(a.EmployeeId) ? empNames[a.EmployeeId].Name : "Unknown";
        var empCode = empNames.ContainsKey(a.EmployeeId) ? (empNames[a.EmployeeId].Code ?? "") : "";

        return a.ToDto(typeName, empName, empCode);
      }).ToList();

      return new PagedResult<LeaveAllocationDto>
      {
        Items = dtos,
        TotalCount = pagedAllocations.TotalCount,
        PageNumber = pagination.PageNumber ?? 1,
        PageSize = pagination.PageSize ?? 10
      };
    }

    public async Task<LeaveAllocationDto?> GetByEmployeeAndTypeAsync(string employeeId, string leaveTypeId, string year)
    {
      var allocation = await _allocationRepo.GetByEmployeeAndTypeAsync(employeeId, leaveTypeId, year);
      if (allocation == null) return null;

      var type = await _leaveTypeRepo.GetByIdAsync(leaveTypeId);
      var typeName = type?.Name ?? "Unknown";

      // Fetch Employee Name
      var empNames = await _employeeRepo.GetNamesByIdsAsync(new List<string> { employeeId });
      var empName = empNames.ContainsKey(employeeId) ? empNames[employeeId].Name : "Unknown";

      return allocation.ToDto(typeName, empName);
    }

    public async Task AllocateDaysAsync(CreateAllocationDto dto)
    {
      var allocation = dto.ToEntity();
      await _allocationRepo.CreateAsync(allocation);
    }

    public async Task DeleteAsync(string id) => await _allocationRepo.DeleteAsync(id);

    public async Task InitializeAllocationAsync(string employeeId, string year)
    {
      var leaveTypesPaged = await _leaveTypeRepo.GetPagedAsync(new PaginationParams { PageSize = 100 });
      var leaveTypes = leaveTypesPaged.Items;
      foreach (var type in leaveTypes)
      {
        // Check if exists
        var existing = await _allocationRepo.GetByEmployeeAndTypeAsync(employeeId, type.Id, year);
        if (existing == null)
        {
          var allocation = new LeaveAllocation
          {
            EmployeeId = employeeId,
            LeaveTypeId = type.Id,
            Year = year,
            NumberOfDays = type.IsAccrual ? 0 : type.DefaultDaysPerYear,
            AccruedDays = type.IsAccrual ? type.AccrualRatePerMonth : 0,
            LastAccrualMonth = type.IsAccrual ? DateTime.UtcNow.ToString("yyyy-MM") : "",
            UsedDays = 0
          };
          await _allocationRepo.CreateAsync(allocation);
        }
        else if (existing.NumberOfDays == 0 && type.DefaultDaysPerYear > 0)
        {
          // Fix for existing 0-day allocations
          existing.NumberOfDays = type.DefaultDaysPerYear;
          await _allocationRepo.UpdateAsync(existing.Id, existing);
        }
      }
    }

    public async Task RunMonthlyAccrualAsync()
    {
      var now = DateTime.UtcNow;
      var year = now.Year.ToString();
      var currentMonthKey = now.ToString("yyyy-MM"); // Khóa định dạng: "2026-02"

      // OPT-8: Use GetAllAsync instead of GetPagedAsync(1000) to ensure ALL employees are processed
      var activeEmployees = (await _employeeRepo.GetAllAsync())
      .Where(e => e.JobDetails != null && e.JobDetails.Status != "Resigned")
      .ToList();

      var leaveTypesPaged = await _leaveTypeRepo.GetPagedAsync(new PaginationParams { PageSize = 100 });
      var accrualTypes = leaveTypesPaged.Items.Where(x => x.IsAccrual).ToList();

      foreach (var emp in activeEmployees)
      {
        foreach (var type in accrualTypes)
        {
          var allocation = await _allocationRepo.GetByEmployeeAndTypeAsync(emp.Id, type.Id, year);

          // 1. Khởi tạo nếu chưa có
          if (allocation == null)
          {
            allocation = new LeaveAllocation
            {
              EmployeeId = emp.Id,
              LeaveTypeId = type.Id,
              Year = year,
              LastAccrualMonth = "" // Chưa cộng bao giờ
            };
            await _allocationRepo.CreateAsync(allocation);
          }

          // 2. Kiểm tra xem tháng này đã cộng chưa? (Idempotency check)
          if (allocation.LastAccrualMonth == currentMonthKey)
          {
            continue; // Đã cộng rồi, bỏ qua để tránh trùng lặp
          }

          // 3. Thực hiện cộng dồn
          allocation.AccruedDays += type.AccrualRatePerMonth;
          allocation.LastAccrualMonth = currentMonthKey;
          allocation.UpdatedAt = DateTime.UtcNow;

          await _allocationRepo.UpdateAsync(allocation.Id, allocation);
        }
      }
    }

    public async Task UpdateUsedDaysAsync(string employeeId, string leaveTypeId, string year, double days)
    {
      var allocation = await _allocationRepo.GetByEmployeeAndTypeAsync(employeeId, leaveTypeId, year);
      if (allocation != null)
      {
        allocation.UsedDays += days;
        await _allocationRepo.UpdateAsync(allocation.Id, allocation);
      }
    }

    public async Task RefundDaysAsync(string employeeId, string leaveTypeId, string year, double days)
    {
      var allocation = await _allocationRepo.GetByEmployeeAndTypeAsync(employeeId, leaveTypeId, year);
      if (allocation != null)
      {
        allocation.UsedDays -= days;
        if (allocation.UsedDays < 0) allocation.UsedDays = 0;
        await _allocationRepo.UpdateAsync(allocation.Id, allocation);
      }
    }
  }
}
