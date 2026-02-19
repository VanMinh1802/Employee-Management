using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.Leave;
using MongoDB.Driver;
using Employee.Application.Common.Models; // Add using

namespace Employee.Infrastructure.Repositories.Leave
{
  public class LeaveAllocationRepository : ILeaveAllocationRepository
  {
    private readonly IMongoCollection<LeaveAllocation> _collection;
    private readonly IMongoContext _context;

    public LeaveAllocationRepository(IMongoContext context)
    {
      _context = context;
      _collection = _context.Database.GetCollection<LeaveAllocation>("leave_allocations");
    }

    public async Task<LeaveAllocation?> GetByEmployeeAndTypeAsync(string employeeId, string leaveTypeId, string year) =>
        await _collection.Find(x => x.EmployeeId == employeeId && x.LeaveTypeId == leaveTypeId && x.Year == year && x.IsDeleted != true).FirstOrDefaultAsync();

    public async Task<IEnumerable<LeaveAllocation>> GetByEmployeeAsync(string employeeId, string year) =>
        await _collection.Find(x => x.EmployeeId == employeeId && x.Year == year && x.IsDeleted != true).ToListAsync();

    public async Task<IEnumerable<LeaveAllocation>> GetByEmployeeIdAsync(string employeeId) =>
        await _collection.Find(x => x.EmployeeId == employeeId && x.IsDeleted != true).ToListAsync();

    public async Task CreateAsync(LeaveAllocation allocation)
    {
      if (_context.Session != null)
        await _collection.InsertOneAsync(_context.Session, allocation);
      else
        await _collection.InsertOneAsync(allocation);
    }

    public async Task UpdateAsync(string id, LeaveAllocation allocation)
    {
      if (_context.Session != null)
        await _collection.ReplaceOneAsync(_context.Session, x => x.Id == id, allocation);
      else
        await _collection.ReplaceOneAsync(x => x.Id == id, allocation);
    }

    public async Task DeleteAsync(string id)
    {
      var update = Builders<LeaveAllocation>.Update
          .Set(x => x.IsDeleted, true)
          .Set(x => x.UpdatedAt, DateTime.UtcNow);

      if (_context.Session != null)
        await _collection.UpdateOneAsync(_context.Session, x => x.Id == id, update);
      else
        await _collection.UpdateOneAsync(x => x.Id == id, update);
    }

    public async Task ClearAllAsync() => await _collection.DeleteManyAsync(_ => true);

    public async Task DeleteByEmployeeIdAsync(string employeeId) =>
        await _collection.DeleteManyAsync(x => x.EmployeeId == employeeId);

    public async Task<PagedResult<LeaveAllocation>> GetPagedAsync(PaginationParams pagination, List<string>? employeeIds = null)
    {
      var builder = Builders<LeaveAllocation>.Filter;
      var filter = builder.Eq(x => x.IsDeleted, false);

      if (employeeIds != null && employeeIds.Any())
      {
        filter &= builder.In(x => x.EmployeeId, employeeIds);
      }

      var totalCount = await _collection.CountDocumentsAsync(filter);

      var pageNumber = pagination.PageNumber ?? 1;
      var pageSize = pagination.PageSize ?? 10;

      var items = await _collection.Find(filter)
          .Skip((pageNumber - 1) * pageSize)
          .Limit(pageSize)
          .ToListAsync();

      return new PagedResult<LeaveAllocation>
      {
        Items = items,
        TotalCount = (int)totalCount,
        PageNumber = pagination.PageNumber ?? 1,
        PageSize = pagination.PageSize ?? 10
      };
    }
  }
}
