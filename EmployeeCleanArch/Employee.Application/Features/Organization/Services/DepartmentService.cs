using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Common.Models;
using Employee.Application.Common.Exceptions;
using Employee.Domain.Entities.Organization;

using Employee.Application.Features.Organization.Dtos;
using Employee.Application.Features.Organization.Mappers;

namespace Employee.Application.Features.Organization.Services
{
  public class DepartmentService(IDepartmentRepository repo, ICacheService cache, IEmployeeRepository employeeRepo) : IDepartmentService
  {
    private const string DEPARTMENT_TREE_KEY = "DEPARTMENT_TREE";

    public async Task<PagedResult<DepartmentDto>> GetPagedAsync(PaginationParams pagination)
    {
      var paged = await repo.GetPagedAsync(pagination);
      return new PagedResult<DepartmentDto>
      {
        Items = paged.Items.Select(d => d.ToDto()!).ToList(),
        TotalCount = paged.TotalCount,
        PageNumber = paged.PageNumber,
        PageSize = paged.PageSize
      };
    }

    public async Task<DepartmentDto> GetByIdAsync(string id)
    {
      var dept = await repo.GetByIdAsync(id);
      if (dept == null) throw new NotFoundException($"Department with ID {id} not found.");
      return dept.ToDto()!;
    }

    public async Task<DepartmentDto> CreateAsync(CreateDepartmentDto dto)
    {
      if (!string.IsNullOrEmpty(dto.ParentId))
      {
        var parent = await repo.GetByIdAsync(dto.ParentId);
        if (parent == null) throw new Exception($"Parent department {dto.ParentId} not found");
      }

      var dept = dto.ToEntity();
      await repo.CreateAsync(dept);
      await cache.RemoveAsync(DEPARTMENT_TREE_KEY);
      return dept.ToDto()!;
    }

    public async Task UpdateAsync(string id, UpdateDepartmentDto dto)
    {
      var dept = await repo.GetByIdAsync(id);
      if (dept == null) throw new Exception($"Department {id} not found");

      // 1. Cycle Detection
      if (!string.IsNullOrEmpty(dto.ParentId))
      {
        if (dto.ParentId == id) throw new Exception("A department cannot be its own parent.");

        // Check if ParentId is a descendant of the current department
        var isDescendant = await IsDescendantAsync(id, dto.ParentId);
        if (isDescendant) throw new Exception("A department cannot be a child of its own sub-tree.");

        var parent = await repo.GetByIdAsync(dto.ParentId);
        if (parent == null) throw new Exception($"Parent department {dto.ParentId} not found");
      }

      // Manual Map for Update
      dept.Name = dto.Name ?? string.Empty;
      dept.Description = dto.Description ?? string.Empty;
      dept.ManagerId = dto.ManagerId ?? string.Empty;
      dept.ParentId = dto.ParentId;

      await repo.UpdateAsync(id, dept);
      await cache.RemoveAsync(DEPARTMENT_TREE_KEY);
    }

    private async Task<bool> IsDescendantAsync(string parentId, string potentialDescendantId)
    {
      var children = await repo.GetChildrenAsync(parentId);
      foreach (var child in children)
      {
        if (child.Id == potentialDescendantId) return true;
        if (await IsDescendantAsync(child.Id, potentialDescendantId)) return true;
      }
      return false;
    }

    public async Task<List<DepartmentNodeDto>> GetTreeAsync()
    {
      // 1. Check Cache
      var cachedTree = await cache.GetAsync<List<DepartmentNodeDto>>(DEPARTMENT_TREE_KEY);
      if (cachedTree != null) return cachedTree;

      // 2. If not in cache, get from DB
      var allDepts = await repo.GetAllActiveAsync();
      var rootDepts = allDepts.Where(x => string.IsNullOrEmpty(x.ParentId)).ToList();

      // IMP-2: Fetch manager names for display
      var managerIds = allDepts.Select(d => d.ManagerId).Where(id => !string.IsNullOrEmpty(id)).Cast<string>().Distinct().ToList();
      var managerNames = await employeeRepo.GetNamesByIdsAsync(managerIds);

      var result = new List<DepartmentNodeDto>();
      foreach (var root in rootDepts)
      {
        result.Add(BuildNode(root, allDepts, managerNames));
      }

      // 3. Save to Cache (1 hour)
      await cache.SetAsync(DEPARTMENT_TREE_KEY, result, TimeSpan.FromHours(1));

      return result;
    }

    private DepartmentNodeDto BuildNode(Department dept, List<Department> allDepts, Dictionary<string, (string Name, string Code)> managerNames)
    {
      var node = new DepartmentNodeDto
      {
        Id = dept.Id,
        Name = dept.Name,
        Code = dept.Code,
        ManagerName = !string.IsNullOrEmpty(dept.ManagerId) && managerNames.TryGetValue(dept.ManagerId, out var info) ? info.Name : null // IMP-2 Fix
      };

      var children = allDepts.Where(x => x.ParentId == dept.Id).ToList();
      foreach (var child in children)
      {
        node.Children.Add(BuildNode(child, allDepts, managerNames));
      }

      return node;
    }

    public async Task DeleteAsync(string id)
    {
      // IMP-1: Check employee references
      var hasEmployees = await employeeRepo.ExistsByDepartmentIdAsync(id);
      if (hasEmployees)
        throw new ValidationException("Không thể xóa phòng ban đang có nhân viên.");

      // Check sub-departments
      var children = await repo.GetChildrenAsync(id);
      if (children.Any())
        throw new ValidationException("Không thể xóa phòng ban đang có phòng ban con.");

      await repo.DeleteAsync(id);
      await cache.RemoveAsync(DEPARTMENT_TREE_KEY);
    }
  }
}