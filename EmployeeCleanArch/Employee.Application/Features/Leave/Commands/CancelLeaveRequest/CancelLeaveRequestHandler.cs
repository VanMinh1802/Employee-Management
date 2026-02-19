using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService; // Add this
using MediatR;

namespace Employee.Application.Features.Leave.Commands.CancelLeaveRequest
{
  public class CancelLeaveRequestHandler : IRequestHandler<CancelLeaveRequestCommand>
  {
    private readonly ILeaveRequestRepository _repo;
    private readonly ILeaveAllocationService _allocationService; // Inject Service

    public CancelLeaveRequestHandler(
        ILeaveRequestRepository repo,
        ILeaveAllocationService allocationService)
    {
      _repo = repo;
      _allocationService = allocationService;
    }

    public async Task Handle(CancelLeaveRequestCommand request, CancellationToken cancellationToken)
    {
      var entity = await _repo.GetByIdAsync(request.Id);
      if (entity == null) throw new NotFoundException("Không tìm thấy đơn");

      if (entity.EmployeeId != request.EmployeeId)
        throw new ValidationException("Bạn không có quyền hủy đơn này");

      // Allow canceling Approved requests now (with Refund logic)
      if (entity.Status != "Pending" && entity.Status != "Approved")
        throw new ValidationException("Chỉ được hủy đơn khi đang chờ duyệt hoặc đã duyệt (nhưng chưa nghỉ).");

      // Refund logic
      if (entity.Status == "Approved")
      {
        var year = entity.FromDate.Year.ToString();
        var days = Employee.Application.Common.Utils.DateHelper.CountWorkingDays(entity.FromDate, entity.ToDate);
        await _allocationService.RefundDaysAsync(entity.EmployeeId, entity.LeaveType, year, days);
      }

      // Instead of deleting, we can mark as Cancelled (Soft Delete/Status Update) or Delete.
      // Requirement implies Delete or Cancel. Let's Delete for now as per previous logic, 
      // OR update status to "Cancelled" which is safer for Audit.
      // For simple consistency with previous code, we Delete, but "Cancelled" status is better.
      // Let's stick to DeleteAsync as per original code, but Refund is done.
      await _repo.DeleteAsync(request.Id);
    }
  }
}
