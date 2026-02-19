using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Features.HumanResource.Dtos;
using Employee.Application.Features.HumanResource.Mappers;
using Employee.Application.Features.HumanResource.Events;
using MediatR;

namespace Employee.Application.Features.HumanResource.Commands.CreateEmployee
{
  public class CreateEmployeeHandler : IRequestHandler<CreateEmployeeCommand, EmployeeDto>
  {
    private readonly IEmployeeRepository _repo;
    private readonly IDepartmentService _deptService;
    private readonly IPositionService _posService;
    private readonly IPublisher _publisher;
    private readonly IUnitOfWork _unitOfWork;

    public CreateEmployeeHandler(
        IEmployeeRepository repo,
        IDepartmentService deptService,
        IPositionService posService,
        IPublisher publisher,
        IUnitOfWork unitOfWork)
    {
      _repo = repo;
      _deptService = deptService;
      _posService = posService;
      _publisher = publisher;
      _unitOfWork = unitOfWork;
    }

    public async Task<EmployeeDto> Handle(CreateEmployeeCommand request, CancellationToken cancellationToken)
    {
      await _unitOfWork.BeginTransactionAsync();
      try
      {
        // 1. Kiểm tra trùng mã nhân viên
        var exists = await _repo.ExistsByCodeAsync(request.EmployeeCode);
        if (exists)
          throw new ConflictException($"Mã nhân viên '{request.EmployeeCode}' đã tồn tại!");

        // 1.1 Kiểm tra Tuổi (>= 18)
        var minAgeDate = DateTime.UtcNow.AddYears(-18);
        if (request.PersonalInfo.DateOfBirth > minAgeDate)
        {
          throw new ValidationException("Nhân viên chưa đủ 18 tuổi lao động.");
        }

        // 2. Kiểm tra Phòng ban
        var dept = await _deptService.GetByIdAsync(request.JobDetails.DepartmentId);
        if (dept == null)
          throw new NotFoundException($"Phòng ban có ID '{request.JobDetails.DepartmentId}' không tồn tại!");

        // 3. Kiểm tra Chức vụ
        var pos = await _posService.GetByIdAsync(request.JobDetails.PositionId);
        if (pos == null)
          throw new NotFoundException($"Chức vụ có ID '{request.JobDetails.PositionId}' không tồn tại!");

        // 4. Map từ Command sang Entity
        var dto = new CreateEmployeeDto
        {
          EmployeeCode = request.EmployeeCode,
          FullName = request.FullName,
          Email = request.Email,
          AvatarUrl = request.AvatarUrl,
          PersonalInfo = request.PersonalInfo,
          JobDetails = request.JobDetails,
          BankDetails = request.BankDetails
        };

        var employee = dto.ToEntity();
        employee.CreatedAt = DateTime.UtcNow;

        // 5. Lưu vào DB
        await _repo.CreateAsync(employee);

        // 6. 📢 Bắn sự kiện "Nhân viên đã được tạo"
        var resultDto = employee.ToDto();
        await _publisher.Publish(new EmployeeCreatedEvent(resultDto), cancellationToken);

        await _unitOfWork.CommitTransactionAsync();
        return resultDto;
      }
      catch (Exception)
      {
        await _unitOfWork.RollbackTransactionAsync();
        throw;
      }
    }
  }
}
