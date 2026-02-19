using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.Organization;
using MongoDB.Driver;
using Employee.Application.Common.Models;

namespace Employee.Infrastructure.Repositories.Organization
{
  public class PositionRepository : IPositionRepository
  {
    private readonly IMongoCollection<Position> _collection;

    public PositionRepository(IMongoDatabase database)
    {
      _collection = database.GetCollection<Position>("positions");
    }

    public async Task<Position?> GetByIdAsync(string id) =>
        await _collection.Find(x => x.Id == id && x.IsDeleted != true).FirstOrDefaultAsync();

    public async Task CreateAsync(Position pos) =>
        await _collection.InsertOneAsync(pos);

    public async Task UpdateAsync(string id, Position pos) =>
        await _collection.ReplaceOneAsync(x => x.Id == id, pos);

    public async Task DeleteAsync(string id)
    {
      var update = Builders<Position>.Update
          .Set(x => x.IsDeleted, true)
          .Set(x => x.UpdatedAt, DateTime.UtcNow);
      await _collection.UpdateOneAsync(x => x.Id == id, update);
    }

    public async Task<Dictionary<string, string>> GetNamesByIdsAsync(List<string> ids)
    {
      var filter = Builders<Position>.Filter.And(
          Builders<Position>.Filter.In(x => x.Id, ids),
          Builders<Position>.Filter.Ne(x => x.IsDeleted, true)
      );
      var results = await _collection
          .Find(filter)
          .Project(x => new { x.Id, x.Title })
          .ToListAsync();

      return results.ToDictionary(x => x.Id, x => x.Title);
    }

    public async Task<PagedResult<Position>> GetPagedAsync(PaginationParams pagination)
    {
      var filter = Builders<Position>.Filter.Ne(x => x.IsDeleted, true);
      var totalCount = await _collection.CountDocumentsAsync(filter);
      var query = _collection.Find(filter);

      if (!string.IsNullOrEmpty(pagination.SortBy))
      {
        var sortDefinition = pagination.IsDescending.GetValueOrDefault()
            ? Builders<Position>.Sort.Descending(pagination.SortBy)
            : Builders<Position>.Sort.Ascending(pagination.SortBy);
        query = query.Sort(sortDefinition);
      }

      var items = await query
          .Skip((pagination.PageNumber.GetValueOrDefault(1) - 1) * pagination.PageSize.GetValueOrDefault(20))
          .Limit(pagination.PageSize.GetValueOrDefault(20))
          .ToListAsync();

      return new PagedResult<Position>
      {
        Items = items,
        TotalCount = (int)totalCount,
        PageNumber = pagination.PageNumber.GetValueOrDefault(1),
        PageSize = pagination.PageSize.GetValueOrDefault(20)
      };
    }

    public async Task<List<Position>> GetSubordinatesAsync(string parentId)
    {
      return await _collection.Find(x => x.ParentId == parentId && x.IsDeleted != true).ToListAsync();
    }

    public async Task<List<Position>> GetAllActiveAsync()
    {
      return await _collection.Find(x => x.IsDeleted != true).ToListAsync();
    }

    public async Task ClearAllAsync() => await _collection.DeleteManyAsync(_ => true);
  }
}
