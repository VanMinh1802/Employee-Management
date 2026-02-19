using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using MediatR;

namespace Employee.Application.Features.Leave.Commands.ReviewLeaveRequest
{
  public class ReviewLeaveRequestHandler : IRequestHandler<ReviewLeaveRequestCommand>
  {
    private readonly ILeaveRequestRepository _repo;
    private readonly ILeaveAllocationService _allocationService;
    private readonly IAuditLogService _auditService;

    public ReviewLeaveRequestHandler(
        ILeaveRequestRepository repo,
        ILeaveAllocationService allocationService,
        IAuditLogService auditService)
    {
      _repo = repo;
      _allocationService = allocationService;
      _auditService = auditService;
    }

    public async Task Handle(ReviewLeaveRequestCommand request, CancellationToken cancellationToken)
    {
      var entity = await _repo.GetByIdAsync(request.Id);
      if (entity == null) throw new NotFoundException($"Không tìm thấy đơn nghỉ phép có ID '{request.Id}'");

      var oldStatus = entity.Status;

      // Update
      entity.Status = request.ReviewDto.Status;
      entity.ManagerComment = request.ReviewDto.ManagerComment;
      entity.ApprovedBy = request.ApprovedBy;
      entity.UpdatedAt = DateTime.UtcNow;

      await _repo.UpdateAsync(request.Id, entity);

      // Deduct Balance if Approved
      if (entity.Status == "Approved")
      {
        var year = entity.FromDate.Year.ToString();
        // Fix: Use DateHelper for accurate deduction (exclude weekends)
        var days = Employee.Application.Common.Utils.DateHelper.CountWorkingDays(entity.FromDate, entity.ToDate);
        await _allocationService.UpdateUsedDaysAsync(entity.EmployeeId, entity.LeaveType, year, days);
      }

      // Log
      await _auditService.LogAsync(
          userId: request.ApprovedBy,
          userName: "Manager", // Cần lấy tên thật nếu muốn
          action: "REVIEW_LEAVE_REQUEST",
          tableName: "LeaveRequests",
          recordId: request.Id,
          oldVal: new { Status = oldStatus },
          newVal: new { entity.Status, entity.ManagerComment }
      );
    }
  }
}
