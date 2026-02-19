using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Common.Exceptions;
using Employee.Application.Features.HumanResource.Dtos;
using Employee.Application.Features.HumanResource.Mappers;
using Employee.Domain.Entities.HumanResource;
using Employee.Application.Features.HumanResource.Events;
using MediatR;
using Employee.Domain.Entities.ValueObjects; // Để dùng SalaryComponents
using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Models;

namespace Employee.Application.Features.HumanResource.Services
{
  public class ContractService : IContractService
  {
    private readonly IContractRepository _repo;
    private readonly IEmployeeRepository _empRepo;
    private readonly IAuditLogService _auditService;
    private readonly ICurrentUser _currentUser; // Use application interface
    private readonly IPublisher _publisher;
    private readonly IUnitOfWork _unitOfWork;

    public ContractService(
        IContractRepository repo,
        IEmployeeRepository empRepo,
        IAuditLogService audit,
        ICurrentUser currentUser,
        IPublisher publisher,
        IUnitOfWork unitOfWork)
    {
      _repo = repo;
      _empRepo = empRepo;
      _auditService = audit;
      _currentUser = currentUser;
      _publisher = publisher;
      _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<ContractDto>> GetPagedAsync(PaginationParams pagination)
    {
      var pagedEntity = await _repo.GetPagedAsync(pagination);
      return new PagedResult<ContractDto>
      {
        Items = pagedEntity.Items.Select(c => c.ToDto()).ToList(),
        TotalCount = pagedEntity.TotalCount,
        PageNumber = pagedEntity.PageNumber,
        PageSize = pagedEntity.PageSize
      };
    }

    public async Task<ContractDto> GetByIdAsync(string id)
    {
      var contract = await _repo.GetByIdAsync(id);
      if (contract == null) throw new NotFoundException($"Contract with ID {id} not found.");
      return contract.ToDto();
    }

    public async Task<IEnumerable<ContractDto>> GetByEmployeeIdAsync(string empId)
    {
      var list = await _repo.GetByEmployeeIdAsync(empId);
      return list.Select(c => c.ToDto());
    }

    public async Task<ContractDto> CreateAsync(CreateContractDto dto)
    {
      await _unitOfWork.BeginTransactionAsync();
      try
      {
        // 1. Validate: Nhân viên có tồn tại không?
        var emp = await _empRepo.GetByIdAsync(dto.EmployeeId);
        if (emp == null) throw new NotFoundException($"Nhân viên có ID '{dto.EmployeeId}' không tồn tại!");

        // 2. Validate: Dates & Salary
        if (dto.EndDate.HasValue && dto.EndDate < dto.StartDate)
          throw new ValidationException("Ngày kết thúc hợp đồng không được trước ngày bắt đầu");

        if (dto.Salary.BasicSalary < 0)
          throw new ValidationException("Lương cơ bản không được âm.");

        // 🛑 2.5: Auto-expire old contracts (Logic: If new starts AFTER old, expire old)
        var activeContracts = (await _repo.GetByEmployeeIdAsync(dto.EmployeeId))
            .Where(c => c.Status == "Active").ToList();

        var contractsToExpire = new List<ContractEntity>();
        var excludedIds = new List<string>(); // IDs to exclude from overlap check

        foreach (var oldC in activeContracts)
        {
          if (dto.StartDate > oldC.StartDate)
          {
            // Valid case for auto-expiry
            contractsToExpire.Add(oldC);
            excludedIds.Add(oldC.Id);
          }
          else
          {
            // Invalid case: New contract overlaps start date of existing active one
            // We DON'T resolve this automatically. User must fix dates or terminate manually.
            // These will naturally be caught by ExistsOverlapAsync below because they are NOT in excludedIds.
          }
        }

        // 🛑 2.6: Check OVERLAP (Excluding the ones we are about to expire)
        var isOverlap = await _repo.ExistsOverlapAsync(dto.EmployeeId, dto.StartDate, dto.EndDate, excludedIds);
        if (isOverlap)
        {
          throw new ValidationException("Thời gian hợp đồng mới bị trùng lặp với một bản ghi khác (đã tồn tại hoặc chưa kết thúc). Vui lòng kiểm tra lại lịch sử hợp đồng.");
        }

        // ⚡ ACTION: Perform Auto-expiry
        foreach (var oldC in contractsToExpire)
        {
          oldC.Status = "Expired";
          oldC.EndDate = dto.StartDate.AddDays(-1);
          oldC.UpdatedAt = DateTime.UtcNow;
          await _repo.UpdateAsync(oldC.Id, oldC);
        }

        // 3. Map DTO sang Entity. 
        var contract = new ContractEntity
        {
          EmployeeId = dto.EmployeeId,
          ContractCode = dto.ContractCode,
          Type = dto.ContractType, // Fixed name
          StartDate = dto.StartDate,
          EndDate = dto.EndDate,
          Status = "Active",
          Salary = new SalaryComponents
          {
            BasicSalary = dto.Salary.BasicSalary,
            TransportAllowance = dto.Salary.TransportAllowance,
            LunchAllowance = dto.Salary.LunchAllowance,
            OtherAllowance = dto.Salary.OtherAllowance
          }
        };

        await _repo.CreateAsync(contract);

        // 📢 4. Phát hành sự kiện tự động hóa (Onboarding automation)
        // Lưu ý: InitializeLeaveOnContractHandler sẽ tham gia vào Transaction này nhờ Scoped IMongoContext
        await _publisher.Publish(new ContractCreatedEvent(contract.EmployeeId, contract.Id));

        await _unitOfWork.CommitTransactionAsync();

        return contract.ToDto();
      }
      catch (Exception)
      {
        await _unitOfWork.RollbackTransactionAsync();
        throw;
      }
    }

    public async Task UpdateAsync(string id, UpdateContractDto dto)
    {
      var contract = await _repo.GetByIdAsync(id);
      if (contract == null) throw new NotFoundException($"Không tìm thấy hợp đồng ID '{id}'");

      // 1. Nếu thay đổi EndDate, phải check overlap (Bỏ qua chính nó)
      // 1. Nếu thay đổi EndDate, phải check overlap (Bỏ qua chính nó)
      if (dto.EndDate != contract.EndDate)
      {
        // Sử dụng Repo logic chuẩn để check overlap, loại trừ chính hợp đồng đang update
        var isOverlap = await _repo.ExistsOverlapAsync(contract.EmployeeId, contract.StartDate, dto.EndDate, new List<string> { id });
        if (isOverlap)
        {
          throw new ValidationException($"Cập nhật thất bại: Thời gian hợp đồng trùng lặp với một hợp đồng khác của nhân viên.");
        }
      }

      // 2. Map data
      contract.EndDate = dto.EndDate;
      contract.UpdatedAt = DateTime.UtcNow;

      if (dto.Salary != null)
      {
        contract.Salary = new SalaryComponents
        {
          BasicSalary = dto.Salary.BasicSalary,
          TransportAllowance = dto.Salary.TransportAllowance,
          LunchAllowance = dto.Salary.LunchAllowance,
          OtherAllowance = dto.Salary.OtherAllowance
        };
      }

      await _repo.UpdateAsync(id, contract);

      // 3. Log
      await _auditService.LogAsync(
          userId: _currentUser.UserId,
          userName: _currentUser.UserName ?? "Unknown",
          action: "UPDATE_CONTRACT",
          tableName: "Contracts",
          recordId: id,
          oldVal: new { Note = "Audit update" },
          newVal: new { EndDate = dto.EndDate, BasicSalary = dto.Salary?.BasicSalary }
      );
    }

    public async Task TerminateAsync(string id)
    {
      var contract = await _repo.GetByIdAsync(id);
      if (contract == null) throw new NotFoundException($"Không tìm thấy hợp đồng có ID '{id}'");

      if (contract.Status == "Terminated")
        throw new ValidationException("Hợp đồng này đã bị chấm dứt trước đó.");

      // Update status and EndDate
      contract.Status = "Terminated";
      contract.EndDate = DateTime.UtcNow;
      contract.UpdatedAt = DateTime.UtcNow;

      await _repo.UpdateAsync(id, contract);

      // Audit Log
      await _auditService.LogAsync(
          userId: _currentUser.UserId,
          userName: _currentUser.UserName ?? "Unknown",
          action: "TERMINATE_CONTRACT",
          tableName: "Contracts",
          recordId: id,
          oldVal: new { Status = "Active" },
          newVal: new { Status = "Terminated" }
      );
    }

    public async Task DeleteAsync(string id) => await _repo.DeleteAsync(id);
  }
}