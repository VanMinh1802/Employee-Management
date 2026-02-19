using Employee.Application.Common.Models;
using Employee.Domain.Entities.HumanResource;

namespace Employee.Application.Common.Interfaces.Organization.IRepository;

public interface IContractRepository
{
  Task<ContractEntity?> GetByIdAsync(string id);

  // Lấy danh sách hợp đồng của 1 nhân viên
  Task<List<ContractEntity>> GetByEmployeeIdAsync(string employeeId);

  Task CreateAsync(ContractEntity contract);
  Task UpdateAsync(string id, ContractEntity contract);
  Task DeleteAsync(string id);

  Task<List<ContractSalaryProjection>> GetActiveSalaryInfoAsync();

  Task<PagedResult<ContractEntity>> GetPagedAsync(PaginationParams pagination);
  Task<bool> ExistsOverlapAsync(string employeeId, DateTime startDate, DateTime? endDate, List<string>? excludedIds = null);
  Task<List<ContractEntity>> GetExpiredActiveContractsAsync(DateTime currentDate); // For Background Job
  Task ClearAllAsync();
  Task DeleteByEmployeeIdAsync(string employeeId); // IMP-3
}
