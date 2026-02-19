using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Models;
using Employee.Domain.Entities.Leave;
using MongoDB.Driver;

namespace Employee.Infrastructure.Repositories.Leave
{
  public class LeaveRequestRepository : ILeaveRequestRepository
  {
    private readonly IMongoCollection<LeaveRequest> _collection;
    private readonly IMongoContext _context;

    public LeaveRequestRepository(IMongoContext context)
    {
      _context = context;
      _collection = _context.Database.GetCollection<LeaveRequest>("leave_requests");
    }

    public async Task<List<LeaveRequest>> GetByEmployeeIdAsync(string employeeId) =>
        await _collection.Find(x => x.EmployeeId == employeeId && x.IsDeleted != true).ToListAsync();

    public async Task<LeaveRequest?> GetByIdAsync(string id) =>
        await _collection.Find(x => x.Id == id && x.IsDeleted != true).FirstOrDefaultAsync();

    public async Task CreateAsync(LeaveRequest request)
    {
      if (_context.Session != null)
        await _collection.InsertOneAsync(_context.Session, request);
      else
        await _collection.InsertOneAsync(request);
    }

    public async Task UpdateAsync(string id, LeaveRequest request)
    {
      if (_context.Session != null)
        await _collection.ReplaceOneAsync(_context.Session, x => x.Id == id, request);
      else
        await _collection.ReplaceOneAsync(x => x.Id == id, request);
    }

    public async Task DeleteAsync(string id)
    {
      var update = Builders<LeaveRequest>.Update
          .Set(x => x.IsDeleted, true)
          .Set(x => x.UpdatedAt, DateTime.UtcNow);

      if (_context.Session != null)
        await _collection.UpdateOneAsync(_context.Session, x => x.Id == id, update);
      else
        await _collection.UpdateOneAsync(x => x.Id == id, update);
    }

    public async Task<PagedResult<LeaveRequest>> GetPagedAsync(PaginationParams pagination)
    {
      var filter = Builders<LeaveRequest>.Filter.Eq(x => x.IsDeleted, false);
      var totalCount = await _collection.CountDocumentsAsync(filter);
      var query = _collection.Find(filter);

      if (!string.IsNullOrEmpty(pagination.SortBy))
      {
        var sortDefinition = pagination.IsDescending.GetValueOrDefault()
            ? Builders<LeaveRequest>.Sort.Descending(pagination.SortBy)
            : Builders<LeaveRequest>.Sort.Ascending(pagination.SortBy);
        query = query.Sort(sortDefinition);
      }
      else
      {
        query = query.Sort(Builders<LeaveRequest>.Sort.Descending(x => x.FromDate));
      }

      var items = await query
          .Skip((pagination.PageNumber.GetValueOrDefault(1) - 1) * pagination.PageSize.GetValueOrDefault(20))
          .Limit(pagination.PageSize.GetValueOrDefault(20))
          .ToListAsync();

      return new PagedResult<LeaveRequest>
      {
        Items = items,
        TotalCount = (int)totalCount,
        PageNumber = pagination.PageNumber.GetValueOrDefault(1),
        PageSize = pagination.PageSize.GetValueOrDefault(20)
      };
    }

    public async Task<bool> ExistsOverlapAsync(string employeeId, DateTime from, DateTime to)
    {
      var filter = Builders<LeaveRequest>.Filter.And(
          Builders<LeaveRequest>.Filter.Eq(x => x.IsDeleted, false),
          Builders<LeaveRequest>.Filter.Eq(x => x.EmployeeId, employeeId),
          Builders<LeaveRequest>.Filter.Ne(x => x.Status, "Rejected"),
          Builders<LeaveRequest>.Filter.Ne(x => x.Status, "Cancelled"),
          Builders<LeaveRequest>.Filter.Lte(x => x.FromDate, to),
          Builders<LeaveRequest>.Filter.Gte(x => x.ToDate, from)
      );
      return await _collection.Find(filter).AnyAsync();
    }

    public async Task ClearAllAsync() => await _collection.DeleteManyAsync(_ => true);

    public async Task DeleteByEmployeeIdAsync(string employeeId) =>
        await _collection.DeleteManyAsync(x => x.EmployeeId == employeeId);
  }
}
