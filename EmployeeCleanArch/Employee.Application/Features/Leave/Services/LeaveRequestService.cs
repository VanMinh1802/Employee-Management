using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Models;
using Employee.Application.Features.Leave.Dtos;
using Employee.Application.Features.Leave.Mappers;
using MongoDB.Driver;
using Employee.Domain.Entities.Leave;

namespace Employee.Application.Features.Leave.Services
{
  public class LeaveRequestService : ILeaveRequestService
  {
    private readonly ILeaveRequestRepository _repo;
    private readonly IEmployeeRepository _empRepo;
    private readonly ILeaveAllocationService _allocationService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMongoContext _context;

    public LeaveRequestService(
        ILeaveRequestRepository repo,
        IEmployeeRepository empRepo,
        ILeaveAllocationService allocationService,
        IUnitOfWork unitOfWork,
        IMongoContext context)
    {
      _repo = repo;
      _empRepo = empRepo;
      _allocationService = allocationService;
      _unitOfWork = unitOfWork;
      _context = context;
    }

    public async Task<IEnumerable<LeaveRequestDto>> GetByEmployeeIdAsync(string employeeId)
    {
      var requests = await _repo.GetByEmployeeIdAsync(employeeId);
      var emp = await _empRepo.GetByIdAsync(employeeId);
      var name = emp?.FullName ?? "Unknown";
      var code = emp?.EmployeeCode ?? "Unknown";

      // Map LeaveTypeId -> Name
      var leaveTypesPaged = await _allocationService.GetBalanceByEmployeeIdAsync(employeeId);
      var typeMap = leaveTypesPaged.GroupBy(t => t.LeaveTypeId).ToDictionary(g => g.Key, g => g.First().LeaveTypeName);

      // Re-fetching leave types properly for resolution
      var pagedTypes = await _context.Database.GetCollection<LeaveType>("leave_types").Find(_ => true).ToListAsync();
      var typesMap = pagedTypes.GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.First().Name);

      return requests.Select(r =>
      {
        var typeName = typesMap.GetValueOrDefault(r.LeaveType) ?? r.LeaveType;
        return r.ToDto(name, code, leaveTypeName: typeName);
      }).ToList();
    }

    public async Task ApproveAsync(string id)
    {
      await _unitOfWork.BeginTransactionAsync();
      try
      {
        var request = await _repo.GetByIdAsync(id);
        if (request == null) throw new NotFoundException("Leave request not found");

        if (request.Status != "Pending")
          throw new ValidationException("Only pending requests can be approved.");

        // 1. Calculate days
        var totalDays = (request.ToDate - request.FromDate).TotalDays + 1;

        // 2. Update status
        request.Status = "Approved";
        request.UpdatedAt = DateTime.UtcNow;
        await _repo.UpdateAsync(id, request);

        // 3. Deduct from Allocation
        await _allocationService.UpdateUsedDaysAsync(
            request.EmployeeId,
            request.LeaveType,
            request.FromDate.Year.ToString(),
            totalDays);

        await _unitOfWork.CommitTransactionAsync();
      }
      catch (Exception)
      {
        await _unitOfWork.RollbackTransactionAsync();
        throw;
      }
    }

    public async Task RejectAsync(string id, string reason)
    {
      var request = await _repo.GetByIdAsync(id);
      if (request == null) throw new NotFoundException("Leave request not found");

      if (request.Status != "Pending")
        throw new ValidationException("Only pending requests can be rejected.");

      request.Status = "Rejected";
      request.ManagerComment = reason;
      request.UpdatedAt = DateTime.UtcNow;

      await _repo.UpdateAsync(id, request);
    }

    public async Task UpdateAsync(string id, string employeeId, UpdateLeaveRequestDto dto)
    {
      var request = await _repo.GetByIdAsync(id);
      if (request == null) throw new NotFoundException("Not found");

      if (request.EmployeeId != employeeId) throw new ValidationException("Unauthorized");

      // Chỉ cho sửa đơn Pending
      if (request.Status != "Pending")
        throw new ValidationException("Chỉ có thể sửa đơn ở trạng thái Pending.");

      request.FromDate = dto.FromDate;
      request.ToDate = dto.ToDate;
      request.Reason = dto.Reason;
      request.LeaveType = dto.LeaveType;

      await _repo.UpdateAsync(id, request);
    }

    public async Task<LeaveRequestDto> CreateAsync(string employeeId, CreateLeaveRequestDto dto)
    {
      var request = dto.ToEntity(employeeId);
      request.Status = "Pending";
      await _repo.CreateAsync(request);

      // Fetch employee info for DTO
      var emp = await _empRepo.GetByIdAsync(request.EmployeeId);
      var name = emp?.FullName ?? "Unknown";
      var code = emp?.EmployeeCode ?? "Unknown";

      return request.ToDto(name, code);
    }

    public async Task CancelAsync(string id, string employeeId)
    {
      var request = await _repo.GetByIdAsync(id);
      if (request == null) throw new NotFoundException("Leave request not found");

      // Allow cancellation if Pending
      if (request.Status != "Pending")
      {
        throw new ValidationException("Only pending requests can be cancelled.");
      }

      if (request.EmployeeId != employeeId)
      {
        throw new ValidationException("You can only cancel your own requests.");
      }

      request.Status = "Cancelled";
      await _repo.UpdateAsync(id, request);
    }

    public async Task<bool> ExistsOverlapAsync(string employeeId, DateTime from, DateTime to)
    {
      return await _repo.ExistsOverlapAsync(employeeId, from, to);
    }

    public async Task<LeaveRequestDto> GetByIdAsync(string id)
    {
      var request = await _repo.GetByIdAsync(id);
      if (request == null) throw new NotFoundException($"Leave request with ID {id} not found.");

      var emp = await _empRepo.GetByIdAsync(request.EmployeeId);
      var name = emp?.FullName ?? "Unknown";
      var code = emp?.EmployeeCode ?? "Unknown";

      // Map LeaveType ID to Name
      var leaveType = await _context.Database.GetCollection<LeaveType>("leave_types")
          .Find(t => t.Id == request.LeaveType).FirstOrDefaultAsync();
      var typeName = leaveType?.Name ?? request.LeaveType;

      return request.ToDto(name, code, leaveTypeName: typeName);
    }

    public async Task<PagedResult<LeaveRequestListDto>> GetPagedListAsync(PaginationParams pagination)
    {
      var pagedRequests = await _repo.GetPagedAsync(pagination);

      // Collect identifiers for optimized joins
      var employeeIds = pagedRequests.Items.Select(r => r.EmployeeId).Distinct().ToList();
      var leaveTypeIds = pagedRequests.Items.Select(r => r.LeaveType).Distinct().ToList();

      // Optimized join - Only query needed employee IDs
      var employeeNames = await _empRepo.GetNamesByIdsAsync(employeeIds);

      // Fetch LeaveType names
      var leaveTypes = await _context.Database.GetCollection<LeaveType>("leave_types")
          .Find(Builders<LeaveType>.Filter.In(t => t.Id, leaveTypeIds)).ToListAsync();
      var typeMap = leaveTypes.GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.First().Name);

      var dtos = pagedRequests.Items.Select(r => new LeaveRequestListDto
      {
        Id = r.Id,
        EmployeeCode = employeeNames.GetValueOrDefault(r.EmployeeId).Code ?? "Unknown",
        EmployeeName = employeeNames.GetValueOrDefault(r.EmployeeId).Name ?? "Unknown",
        AvatarUrl = null,
        LeaveType = typeMap.GetValueOrDefault(r.LeaveType) ?? r.LeaveType,
        FromDate = r.FromDate,
        ToDate = r.ToDate,
        Status = r.Status,
        Reason = r.Reason
      }).ToList();

      return new PagedResult<LeaveRequestListDto>
      {
        Items = dtos,
        TotalCount = pagedRequests.TotalCount,
        PageNumber = pagedRequests.PageNumber,
        PageSize = pagedRequests.PageSize
      };
    }
  }
}
