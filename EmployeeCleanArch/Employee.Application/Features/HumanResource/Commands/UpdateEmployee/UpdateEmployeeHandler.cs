using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Features.HumanResource.Dtos;
using Employee.Application.Features.HumanResource.Mappers;
using Employee.Application.Features.HumanResource.Events; // Add namespace for Events
using MediatR;

namespace Employee.Application.Features.HumanResource.Commands.UpdateEmployee
{
  public class UpdateEmployeeHandler : IRequestHandler<UpdateEmployeeCommand>
  {
    private readonly IEmployeeRepository _repo;
    private readonly IDepartmentService _deptService;
    private readonly IPositionService _posService;
    private readonly IPublisher _publisher; // Decoupled: dùng Publisher

    public UpdateEmployeeHandler(
        IEmployeeRepository repo,
        IDepartmentService deptService,
        IPositionService posService,
        IPublisher publisher)
    {
      _repo = repo;
      _deptService = deptService;
      _posService = posService;
      _publisher = publisher;
    }

    public async Task Handle(UpdateEmployeeCommand request, CancellationToken cancellationToken)
    {
      var oldEmp = await _repo.GetByIdAsync(request.Id);
      if (oldEmp == null) throw new NotFoundException($"Không tìm thấy nhân viên có ID '{request.Id}'");

      // 0. Concurrency Check (Optimistic Locking)
      if (oldEmp.Version != request.Version)
      {
        throw new ConcurrencyException("Dữ liệu phiên bản cũ (Version mismatch). Vui lòng tải lại.");
      }

      // 1. Kiểm tra Phòng ban (nếu có thay đổi)
      if (oldEmp.JobDetails.DepartmentId != request.JobDetails.DepartmentId)
      {
        var dept = await _deptService.GetByIdAsync(request.JobDetails.DepartmentId);
        if (dept == null) throw new NotFoundException($"Phòng ban có ID '{request.JobDetails.DepartmentId}' không tồn tại!");
      }

      // 2. Kiểm tra Chức vụ
      if (oldEmp.JobDetails.PositionId != request.JobDetails.PositionId)
      {
        var pos = await _posService.GetByIdAsync(request.JobDetails.PositionId);
        if (pos == null) throw new NotFoundException($"Chức vụ có ID '{request.JobDetails.PositionId}' không tồn tại!");
      }

      var oldVal = new
      {
        Name = oldEmp.FullName,
        DeptId = oldEmp.JobDetails.DepartmentId,
        PosId = oldEmp.JobDetails.PositionId
      };

      // 3. Map từ Command sang Entity (dùng lại UpdateEmployeeDto nếu muốn hoặc map thủ công)
      // convert command to dto to use existing mapper extension
      var dto = new UpdateEmployeeDto
      {
        Id = request.Id,
        FullName = request.FullName,
        Email = request.Email,
        AvatarUrl = request.AvatarUrl,
        PersonalInfo = request.PersonalInfo,
        JobDetails = request.JobDetails,
        BankDetails = request.BankDetails
      };

      oldEmp.UpdateFromDto(dto);
      oldEmp.UpdatedAt = DateTime.UtcNow;

      // 4. Lưu
      await _repo.UpdateAsync(request.Id, oldEmp, request.Version);

      // 5. 📢 Bắn sự kiện "Nhân viên đã cập nhật" để ghi Log
      await _publisher.Publish(new EmployeeUpdatedEvent(request.Id, oldVal, dto), cancellationToken);
    }
  }
}
