using Employee.Application.Common.Models;
using Employee.Application.Features.HumanResource.Dtos;
using Employee.Application.Features.HumanResource.Mappers;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Exceptions;
using EmployeeEntity = Employee.Domain.Entities.HumanResource.EmployeeEntity;

namespace Employee.Application.Features.HumanResource.Services
{
  public class EmployeeService : IEmployeeService
  {
    private readonly IEmployeeRepository _repo;
    private readonly IDepartmentRepository _deptRepo;
    private readonly IPositionRepository _posRepo;
    private readonly ICurrentUser _currentUser;

    public EmployeeService(
      IEmployeeRepository repo,
      IDepartmentRepository deptRepo,
      IPositionRepository posRepo,
      ICurrentUser currentUser)
    {
      _repo = repo;
      _deptRepo = deptRepo;
      _posRepo = posRepo;
      _currentUser = currentUser;
    }

    public async Task<EmployeeDto> GetByIdAsync(string id)
    {
      var entity = await _repo.GetByIdAsync(id);
      if (entity == null) throw new NotFoundException($"Employee with ID {id} not found.");

      var dto = entity.ToDto();

      // SECURITY CHECK: Hide BankDetails if not Admin/HR or Owner
      var isOwner = _currentUser.EmployeeId == id;
      var isAdminOrHR = _currentUser.IsInRole("Admin") || _currentUser.IsInRole("HR");

      if (!isOwner && !isAdminOrHR)
      {
        dto.BankDetails = null;
      }

      return dto;
    }

    public async Task<PagedResult<EmployeeListDto>> GetPagedListAsync(PaginationParams pagination)
    {
      var pagedEntities = await _repo.GetPagedAsync(pagination);

      // Collect IDs for optimized join
      var deptIds = pagedEntities.Items.Select(e => e.JobDetails.DepartmentId).Distinct().ToList();
      var posIds = pagedEntities.Items.Select(e => e.JobDetails.PositionId).Distinct().ToList();

      // Optimized join - Only query needed IDs
      var depts = await _deptRepo.GetNamesByIdsAsync(deptIds);
      var positions = await _posRepo.GetNamesByIdsAsync(posIds);

      var dtos = pagedEntities.Items.Select(e => new EmployeeListDto
      {
        Id = e.Id,
        EmployeeCode = e.EmployeeCode,
        FullName = e.FullName,
        DepartmentName = depts.GetValueOrDefault(e.JobDetails.DepartmentId) ?? "N/A",
        PositionName = positions.GetValueOrDefault(e.JobDetails.PositionId) ?? "N/A",
        Status = e.JobDetails.Status,
        AvatarUrl = e.AvatarUrl
      }).ToList();

      return new PagedResult<EmployeeListDto>
      {
        Items = dtos,
        TotalCount = pagedEntities.TotalCount,
        PageNumber = pagedEntities.PageNumber,
        PageSize = pagedEntities.PageSize
      };
    }

    public async Task<List<LookupDto>> GetLookupAsync(string? keyword = null)
    {
      return await _repo.GetLookupAsync(keyword, limit: 20);
    }

    public async Task<List<EmployeeOrgNodeDto>> GetOrgChartAsync()
    {
      // P1-FIX: Use GetAllAsync() which filters IsDeleted at DB level
      var allEmployees = await _repo.GetAllAsync();

      // Filter for active employees (DB already excludes soft-deleted)
      var activeEmployees = allEmployees
          .Where(e => e.JobDetails.Status == "Official" || e.JobDetails.Status == "Probation" || e.JobDetails.Status == "Active")
          .ToList();

      // Get position titles for all active employees
      var posIds = activeEmployees.Select(e => e.JobDetails.PositionId).Distinct().ToList();
      var positions = await _posRepo.GetNamesByIdsAsync(posIds);

      // Build hierarchy
      var rootEmployees = activeEmployees.Where(e => string.IsNullOrEmpty(e.JobDetails.ManagerId)).ToList();

      var result = new List<EmployeeOrgNodeDto>();
      foreach (var root in rootEmployees)
      {
        result.Add(BuildEmployeeNode(root, activeEmployees, positions));
      }

      return result;
    }

    private EmployeeOrgNodeDto BuildEmployeeNode(EmployeeEntity emp, List<EmployeeEntity> allEmps, Dictionary<string, string> positions)
    {
      var node = new EmployeeOrgNodeDto
      {
        Id = emp.Id,
        Name = emp.FullName,
        Title = positions.GetValueOrDefault(emp.JobDetails.PositionId) ?? "N/A",
        AvatarUrl = emp.AvatarUrl
      };

      var children = allEmps.Where(e => e.JobDetails.ManagerId == emp.Id).ToList();
      foreach (var child in children)
      {
        node.Children.Add(BuildEmployeeNode(child, allEmps, positions));
      }

      return node;
    }
  }
}