using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.Leave;
using MongoDB.Driver;
using Employee.Application.Common.Models;

namespace Employee.Infrastructure.Repositories.Leave
{
  public class LeaveTypeRepository : ILeaveTypeRepository
  {
    private readonly IMongoCollection<LeaveType> _collection;

    public LeaveTypeRepository(IMongoDatabase database)
    {
      _collection = database.GetCollection<LeaveType>("leave_types");
    }

    public async Task<LeaveType?> GetByIdAsync(string id) =>
        await _collection.Find(x => x.Id == id && x.IsDeleted != true).FirstOrDefaultAsync();

    public async Task<LeaveType?> GetByCodeAsync(string code) =>
        await _collection.Find(x => x.Code == code && x.IsDeleted != true).FirstOrDefaultAsync();

    public async Task CreateAsync(LeaveType leaveType) =>
        await _collection.InsertOneAsync(leaveType);

    public async Task UpdateAsync(string id, LeaveType leaveType) =>
        await _collection.ReplaceOneAsync(x => x.Id == id, leaveType);

    public async Task DeleteAsync(string id)
    {
      var update = Builders<LeaveType>.Update
          .Set(x => x.IsDeleted, true)
          .Set(x => x.UpdatedAt, DateTime.UtcNow);
      await _collection.UpdateOneAsync(x => x.Id == id, update);
    }

    public async Task<PagedResult<LeaveType>> GetPagedAsync(PaginationParams pagination)
    {
      var filter = Builders<LeaveType>.Filter.Eq(x => x.IsDeleted, false);
      var totalCount = await _collection.CountDocumentsAsync(filter);
      var query = _collection.Find(filter);

      if (!string.IsNullOrEmpty(pagination.SortBy))
      {
        var sortDefinition = pagination.IsDescending.GetValueOrDefault()
            ? Builders<LeaveType>.Sort.Descending(pagination.SortBy)
            : Builders<LeaveType>.Sort.Ascending(pagination.SortBy);
        query = query.Sort(sortDefinition);
      }

      var items = await query
          .Skip((pagination.PageNumber.GetValueOrDefault(1) - 1) * pagination.PageSize.GetValueOrDefault(20))
          .Limit(pagination.PageSize.GetValueOrDefault(20))
          .ToListAsync();

      return new PagedResult<LeaveType>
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
