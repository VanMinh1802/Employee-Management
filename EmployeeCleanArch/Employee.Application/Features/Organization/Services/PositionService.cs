using Employee.Application.Common.Exceptions;
using Employee.Domain.Entities.Organization;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Models;

using Employee.Application.Features.Organization.Dtos;
using Employee.Application.Features.Organization.Mappers;

namespace Employee.Application.Features.Organization.Services
{
  public class PositionService : IPositionService
  {
    private readonly IPositionRepository _repo;
    private readonly ICacheService _cache;
    private readonly IEmployeeRepository _employeeRepo;
    private const string POSITION_TREE_KEY = "POSITION_TREE";

    public PositionService(IPositionRepository repo, ICacheService cache, IEmployeeRepository employeeRepo)
    {
      _repo = repo;
      _cache = cache;
      _employeeRepo = employeeRepo;
    }

    public async Task<PagedResult<PositionDto>> GetPagedAsync(PaginationParams pagination)
    {
      var paged = await _repo.GetPagedAsync(pagination);

      // Get all parent IDs to fetch titles
      var parentIds = paged.Items.Where(x => !string.IsNullOrEmpty(x.ParentId)).Select(x => x.ParentId!).Distinct().ToList();
      var parentNames = await _repo.GetNamesByIdsAsync(parentIds);

      var dtos = paged.Items.Select(x =>
      {
        var dto = x.ToDto();
        if (!string.IsNullOrEmpty(x.ParentId) && parentNames.TryGetValue(x.ParentId, out var title))
        {
          dto.ParentTitle = title;
        }
        return dto;
      }).ToList();

      return new PagedResult<PositionDto>
      {
        Items = dtos,
        TotalCount = paged.TotalCount,
        PageNumber = paged.PageNumber,
        PageSize = paged.PageSize
      };
    }

    public async Task<PositionDto> GetByIdAsync(string id)
    {
      var entity = await _repo.GetByIdAsync(id);
      if (entity == null) throw new NotFoundException($"Position with ID {id} not found.");

      var dto = entity.ToDto();
      if (!string.IsNullOrEmpty(entity.ParentId))
      {
        var parent = await _repo.GetByIdAsync(entity.ParentId);
        dto.ParentTitle = parent?.Title;
      }
      return dto;
    }

    public async Task<string> CreateAsync(CreatePositionDto dto)
    {
      if (!string.IsNullOrEmpty(dto.ParentId))
      {
        var parent = await _repo.GetByIdAsync(dto.ParentId);
        if (parent == null) throw new Exception("Không tìm thấy chức vụ cấp trên");
      }

      var pos = dto.ToEntity();

      if (pos.SalaryRange == null)
      {
        pos.SalaryRange = new Domain.Entities.ValueObjects.SalaryRange();
      }

      pos.CreatedAt = DateTime.UtcNow;
      await _repo.CreateAsync(pos);
      await _cache.RemoveAsync(POSITION_TREE_KEY); // Invalidate Cache
      return pos.Id;
    }

    public async Task UpdateAsync(string id, UpdatePositionDto dto)
    {
      var existing = await _repo.GetByIdAsync(id);
      if (existing == null) throw new NotFoundException("Không tìm thấy chức vụ");

      // Cycle Detection
      if (!string.IsNullOrEmpty(dto.ParentId))
      {
        if (dto.ParentId == id) throw new Exception("Một chức năng không thể làm cấp trên của chính nó.");

        var isSubordinate = await IsSubordinateAsync(id, dto.ParentId);
        if (isSubordinate) throw new Exception("Không thể đặt cấp trên là một chức vụ thuộc cấp dưới của mình.");

        var parent = await _repo.GetByIdAsync(dto.ParentId);
        if (parent == null) throw new Exception("Không tìm thấy chức vụ cấp trên");
      }

      existing.UpdateFromDto(dto);
      existing.UpdatedAt = DateTime.UtcNow;
      await _repo.UpdateAsync(id, existing);
      await _cache.RemoveAsync(POSITION_TREE_KEY); // Invalidate Cache
    }

    private async Task<bool> IsSubordinateAsync(string parentId, string potentialSubordinateId)
    {
      var children = await _repo.GetSubordinatesAsync(parentId);
      foreach (var child in children)
      {
        if (child.Id == potentialSubordinateId) return true;
        if (await IsSubordinateAsync(child.Id, potentialSubordinateId)) return true;
      }
      return false;
    }

    public async Task<List<PositionNodeDto>> GetTreeAsync()
    {
      // 1. Check Cache
      var cachedTree = await _cache.GetAsync<List<PositionNodeDto>>(POSITION_TREE_KEY);
      if (cachedTree != null) return cachedTree;

      // 2. If not in cache, get from DB
      var allPositions = await _repo.GetAllActiveAsync();
      var rootPositions = allPositions.Where(x => string.IsNullOrEmpty(x.ParentId)).ToList();

      var result = new List<PositionNodeDto>();
      foreach (var root in rootPositions)
      {
        result.Add(BuildNode(root, allPositions));
      }

      // 3. Save to Cache (1 hour)
      await _cache.SetAsync(POSITION_TREE_KEY, result, TimeSpan.FromHours(1));

      return result;
    }

    private PositionNodeDto BuildNode(Position pos, List<Position> allPositions)
    {
      var node = new PositionNodeDto
      {
        Id = pos.Id,
        Title = pos.Title,
        Code = pos.Code
      };

      var children = allPositions.Where(x => x.ParentId == pos.Id).ToList();
      foreach (var child in children)
      {
        node.Children.Add(BuildNode(child, allPositions));
      }

      return node;
    }

    public async Task DeleteAsync(string id)
    {
      // IMP-1: Check employee references
      var hasEmployees = await _employeeRepo.ExistsByPositionIdAsync(id);
      if (hasEmployees)
        throw new ValidationException("Không thể xóa chức vụ đang có nhân viên.");

      // Check child positions
      var allPositions = await _repo.GetAllActiveAsync();
      if (allPositions.Any(p => p.ParentId == id))
        throw new ValidationException("Không thể xóa chức vụ đang có chức vụ con.");

      await _repo.DeleteAsync(id);
      await _cache.RemoveAsync(POSITION_TREE_KEY);
    }
  }
}