using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Features.Leave.Dtos;
using Employee.Application.Features.Leave.Mappers;
using MediatR;
using Employee.Application.Common.Utils; // For DateHelper

namespace Employee.Application.Features.Leave.Commands.CreateLeaveRequest
{
  public class CreateLeaveRequestHandler : IRequestHandler<CreateLeaveRequestCommand, LeaveRequestDto>
  {
    private readonly ILeaveRequestRepository _repo;
    private readonly IEmployeeRepository _empRepo;
    private readonly ILeaveAllocationService _allocationService;

    public CreateLeaveRequestHandler(
        ILeaveRequestRepository repo,
        IEmployeeRepository empRepo,
        ILeaveAllocationService allocationService)
    {
      _repo = repo;
      _empRepo = empRepo;
      _allocationService = allocationService;
    }

    public async Task<LeaveRequestDto> Handle(CreateLeaveRequestCommand request, CancellationToken cancellationToken)
    {
      // 1. Validate ngày tháng
      if (request.ToDate < request.FromDate)
        throw new ValidationException("Ngày kết thúc phải sau ngày bắt đầu");

      // 1.1 Check Overlap (Chống trùng lịch)
      var hasOverlap = await _repo.ExistsOverlapAsync(request.EmployeeId, request.FromDate, request.ToDate);
      if (hasOverlap)
      {
        throw new ConflictException("Khoảng thời gian này bạn đã có đơn nghỉ phép khác (đang chờ duyệt hoặc đã duyệt).");
      }

      // 2. Check số dư (Balance Validation)
      // Fix: Dùng Working Days (bỏ T7/CN) thay vì TotalDays
      var daysRequested = Employee.Application.Common.Utils.DateHelper.CountWorkingDays(request.FromDate, request.ToDate);

      var year = request.FromDate.Year.ToString();
      var balance = await _allocationService.GetByEmployeeAndTypeAsync(request.EmployeeId, request.LeaveType, year);
      var currentBalance = balance?.RemainingDays ?? 0;

      if (currentBalance < daysRequested)
      {
        throw new ValidationException($"Số dư phép không đủ. Hiện có {currentBalance}, yêu cầu {daysRequested} (chỉ tính ngày làm việc).");
      }

      // 3. Map to Entity
      var dto = new CreateLeaveRequestDto
      {
        LeaveType = request.LeaveType,
        FromDate = request.FromDate,
        ToDate = request.ToDate,
        Reason = request.Reason
      };
      var entity = dto.ToEntity(request.EmployeeId);

      // 4. Save
      await _repo.CreateAsync(entity);

      // 5. Return DTO
      var emp = await _empRepo.GetByIdAsync(request.EmployeeId);
      var name = emp?.FullName ?? "Unknown";
      var code = emp?.EmployeeCode ?? "Unknown";

      return entity.ToDto(name, code);
    }
  }
}
