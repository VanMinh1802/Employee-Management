using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.Attendance;
using MongoDB.Driver;
using Employee.Application.Common.Models;

namespace Employee.Infrastructure.Repositories.Attendance
{
  public class ShiftRepository : IShiftRepository
  {
    private readonly IMongoCollection<Shift> _collection;

    public ShiftRepository(IMongoDatabase database)
    {
      _collection = database.GetCollection<Shift>("shifts");
    }

    public async Task<Shift?> GetByIdAsync(string id) =>
        await _collection.Find(x => x.Id == id && x.IsDeleted != true).FirstOrDefaultAsync();

    public async Task<Shift?> GetByCodeAsync(string code) =>
        await _collection.Find(x => x.Code == code && x.IsDeleted != true).FirstOrDefaultAsync();

    public Task<Shift?> GetShiftByDateAsync(string employeeId, DateTime date)
    {
      return Task.FromResult<Shift?>(null);
    }

    public async Task CreateAsync(Shift shift) =>
        await _collection.InsertOneAsync(shift);

    public async Task UpdateAsync(string id, Shift shift) =>
        await _collection.ReplaceOneAsync(x => x.Id == id, shift);

    public async Task DeleteAsync(string id)
    {
      var update = Builders<Shift>.Update
          .Set(x => x.IsDeleted, true)
          .Set(x => x.UpdatedAt, DateTime.UtcNow);
      await _collection.UpdateOneAsync(x => x.Id == id, update);
    }

    public async Task<PagedResult<Shift>> GetPagedAsync(PaginationParams pagination)
    {
      var filter = Builders<Shift>.Filter.Eq(x => x.IsDeleted, false);
      var totalCount = await _collection.CountDocumentsAsync(filter);
      var query = _collection.Find(filter);

      if (!string.IsNullOrEmpty(pagination.SortBy))
      {
        var sortDefinition = pagination.IsDescending.GetValueOrDefault()
          ? Builders<Shift>.Sort.Descending(pagination.SortBy)
          : Builders<Shift>.Sort.Ascending(pagination.SortBy);
        query = query.Sort(sortDefinition);
      }

      var items = await query
          .Skip((pagination.PageNumber.GetValueOrDefault(1) - 1) * pagination.PageSize.GetValueOrDefault(20))
          .Limit(pagination.PageSize.GetValueOrDefault(20))
          .ToListAsync();

      return new PagedResult<Shift>
      {
        Items = items,
        TotalCount = (int)totalCount,
        PageNumber = pagination.PageNumber.GetValueOrDefault(1),
        PageSize = pagination.PageSize.GetValueOrDefault(20)
      };
    }

    public async Task ClearAllAsync() => await _collection.DeleteManyAsync(_ => true);
  }
}
