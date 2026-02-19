using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using MediatR;

namespace Employee.Application.Features.Leave.Commands.UpdateLeaveRequest
{
    public class UpdateLeaveRequestHandler : IRequestHandler<UpdateLeaveRequestCommand>
    {
        private readonly ILeaveRequestRepository _repo;

        public UpdateLeaveRequestHandler(ILeaveRequestRepository repo)
        {
            _repo = repo;
        }

        public async Task Handle(UpdateLeaveRequestCommand request, CancellationToken cancellationToken)
        {
            var entity = await _repo.GetByIdAsync(request.Id);
            if (entity == null) throw new NotFoundException($"Không tìm thấy đơn nghỉ phép có ID '{request.Id}'");

            if (entity.EmployeeId != request.EmployeeId)
                throw new ValidationException("Bạn không có quyền sửa đơn này");

            if (entity.Status != "Pending")
                throw new ValidationException("Chỉ được sửa đơn khi đang chờ duyệt");

            // Update fields
            entity.FromDate = request.Dto.FromDate;
            entity.ToDate = request.Dto.ToDate;
            entity.Reason = request.Dto.Reason;
            entity.LeaveType = request.Dto.LeaveType;
            entity.UpdatedAt = DateTime.UtcNow;

            await _repo.UpdateAsync(request.Id, entity);
        }
    }
}
