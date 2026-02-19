using Employee.Domain.Entities.Organization;
using MongoDB.Driver;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Models;

namespace Employee.Infrastructure.Repositories.Organization
{
  public class DepartmentRepository(IMongoDatabase database) : IDepartmentRepository
  {
    private readonly IMongoCollection<Department> _collection = database.GetCollection<Department>("departments");

    public async Task<Department?> GetByIdAsync(string id) =>
        await _collection.Find(x => x.Id == id && x.IsDeleted != true).FirstOrDefaultAsync();

    public async Task CreateAsync(Department department) =>
        await _collection.InsertOneAsync(department);

    public async Task UpdateAsync(string id, Department department) =>
        await _collection.ReplaceOneAsync(x => x.Id == id, department);

    public async Task DeleteAsync(string id)
    {
      var update = Builders<Department>.Update
          .Set(x => x.IsDeleted, true)
          .Set(x => x.UpdatedAt, DateTime.UtcNow);
      await _collection.UpdateOneAsync(x => x.Id == id, update);
    }

    public async Task<Dictionary<string, string>> GetNamesByIdsAsync(List<string> ids)
    {
      var filter = Builders<Department>.Filter.And(
          Builders<Department>.Filter.In(x => x.Id, ids),
          Builders<Department>.Filter.Eq(x => x.IsDeleted, false)
      );
      var results = await _collection
          .Find(filter)
          .Project(x => new { x.Id, x.Name })
          .ToListAsync();

      return results.ToDictionary(x => x.Id, x => x.Name);
    }

    public async Task<PagedResult<Department>> GetPagedAsync(PaginationParams pagination)
    {
      var filter = Builders<Department>.Filter.Eq(x => x.IsDeleted, false);
      var totalCount = await _collection.CountDocumentsAsync(filter);
      var query = _collection.Find(filter);

      if (!string.IsNullOrEmpty(pagination.SortBy))
      {
        var sort = pagination.IsDescending.GetValueOrDefault()
            ? Builders<Department>.Sort.Descending(pagination.SortBy)
            : Builders<Department>.Sort.Ascending(pagination.SortBy);
        query = query.Sort(sort);
      }

      var items = await query
          .Skip((pagination.PageNumber.GetValueOrDefault(1) - 1) * pagination.PageSize.GetValueOrDefault(20))
          .Limit(pagination.PageSize.GetValueOrDefault(20))
          .ToListAsync();

      return new PagedResult<Department>
      {
        Items = items,
        TotalCount = (int)totalCount,
        PageNumber = pagination.PageNumber.GetValueOrDefault(1),
        PageSize = pagination.PageSize.GetValueOrDefault(20)
      };
    }

    public async Task<bool> ExistsByManagerIdAsync(string managerId)
    {
      return await _collection.Find(x => x.ManagerId == managerId).AnyAsync();
    }

    public async Task<List<Department>> GetChildrenAsync(string parentId)
    {
      return await _collection.Find(x => x.ParentId == parentId && x.IsDeleted != true).ToListAsync();
    }

    public async Task<List<Department>> GetAllActiveAsync()
    {
      return await _collection.Find(x => x.IsDeleted != true).ToListAsync();
    }

    public async Task ClearAllAsync() => await _collection.DeleteManyAsync(_ => true);
  }
}
