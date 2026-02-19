using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Models;
using MongoDB.Driver;
using Employee.Domain.Entities.HumanResource;

namespace Employee.Infrastructure.Repositories.HumanResource
{
  public class EmployeeRepository : IEmployeeRepository
  {
    private readonly IMongoCollection<EmployeeEntity> _collection;
    private readonly IMongoContext _context;

    public EmployeeRepository(IMongoContext context)
    {
      _context = context;
      _collection = _context.Database.GetCollection<EmployeeEntity>("employees");
    }

    public async Task<List<EmployeeEntity>> GetAllIncludingDeletedAsync() =>
        await _collection.Find(_ => true).ToListAsync();

    public async Task<EmployeeEntity?> GetByIdAsync(string id) =>
        await _collection.Find(x => x.Id == id && x.IsDeleted != true).FirstOrDefaultAsync();

    public async Task CreateAsync(EmployeeEntity employee)
    {
      if (_context.Session != null)
        await _collection.InsertOneAsync(_context.Session, employee);
      else
        await _collection.InsertOneAsync(employee);
    }

    public async Task UpdateAsync(string id, EmployeeEntity employee, int expectedVersion)
    {
      employee.Version = expectedVersion + 1;
      employee.UpdatedAt = DateTime.UtcNow;

      if (_context.Session != null)
      {
        var result = await _collection.ReplaceOneAsync(
            _context.Session,
            x => x.Id == id && x.Version == expectedVersion,
            employee
        );
        if (result.ModifiedCount == 0) throw new Employee.Application.Common.Exceptions.ConcurrencyException("Retry...");
      }
      else
      {
        var result = await _collection.ReplaceOneAsync(
            x => x.Id == id && x.Version == expectedVersion,
            employee
        );
        if (result.ModifiedCount == 0) throw new Employee.Application.Common.Exceptions.ConcurrencyException("Retry...");
      }
    }

    public async Task DeleteAsync(string id)
    {
      var update = Builders<EmployeeEntity>.Update
          .Set(x => x.IsDeleted, true)
          .Set(x => x.UpdatedAt, DateTime.UtcNow);

      if (_context.Session != null)
        await _collection.UpdateOneAsync(_context.Session, x => x.Id == id, update);
      else
        await _collection.UpdateOneAsync(x => x.Id == id, update);
    }

    public async Task<bool> ExistsByCodeAsync(string code) =>
        await _collection.Find(x => x.EmployeeCode == code && x.IsDeleted == false).AnyAsync();

    public async Task<PagedResult<EmployeeEntity>> GetPagedAsync(PaginationParams pagination)
    {
      var filter = Builders<EmployeeEntity>.Filter.Ne(x => x.IsDeleted, true);
      var totalCount = await _collection.CountDocumentsAsync(filter);
      var query = _collection.Find(filter);

      if (!string.IsNullOrEmpty(pagination.SortBy))
      {
        var sortDefinition = pagination.IsDescending.GetValueOrDefault()
          ? Builders<EmployeeEntity>.Sort.Descending(pagination.SortBy)
          : Builders<EmployeeEntity>.Sort.Ascending(pagination.SortBy);
        query = query.Sort(sortDefinition);
      }

      var items = await query
        .Skip((pagination.PageNumber.GetValueOrDefault(1) - 1) * pagination.PageSize.GetValueOrDefault(20))
        .Limit(pagination.PageSize.GetValueOrDefault(20))
        .ToListAsync();

      return new PagedResult<EmployeeEntity>
      {
        Items = items,
        TotalCount = (int)totalCount,
        PageNumber = pagination.PageNumber.GetValueOrDefault(1),
        PageSize = pagination.PageSize.GetValueOrDefault(20)
      };
    }

    public async Task<List<LookupDto>> GetLookupAsync(string? keyword = null, int limit = 20)
    {
      var filter = Builders<EmployeeEntity>.Filter.Ne(x => x.IsDeleted, true);
      if (!string.IsNullOrEmpty(keyword))
      {
        var keywordFilter = Builders<EmployeeEntity>.Filter.Or(
          Builders<EmployeeEntity>.Filter.Regex(x => x.FullName, new MongoDB.Bson.BsonRegularExpression(keyword, "i")),
          Builders<EmployeeEntity>.Filter.Regex(x => x.EmployeeCode, new MongoDB.Bson.BsonRegularExpression(keyword, "i"))
        );
        filter = Builders<EmployeeEntity>.Filter.And(filter, keywordFilter);
      }

      return await _collection
        .Find(filter)
        .Project(x => new LookupDto
        {
          Id = x.Id,
          Label = x.FullName,
          SecondaryLabel = x.EmployeeCode
        })
        .Limit(limit)
        .ToListAsync();
    }

    public async Task<Dictionary<string, (string Name, string Code)>> GetNamesByIdsAsync(List<string> ids)
    {
      var validIds = ids.Where(id => MongoDB.Bson.ObjectId.TryParse(id, out _)).ToList();
      var filter = Builders<EmployeeEntity>.Filter.In(x => x.Id, validIds);
      var results = await _collection
        .Find(filter)
        .Project(x => new { x.Id, x.FullName, x.EmployeeCode })
        .ToListAsync();

      return results.ToDictionary(x => x.Id, x => (x.FullName, x.EmployeeCode));
    }

    public async Task<List<string>> GetActiveEmployeeIdsAsync()
    {
      var filter = Builders<EmployeeEntity>.Filter.Eq(e => e.IsDeleted, false);
      var projection = Builders<EmployeeEntity>.Projection.Include(e => e.Id);
      var results = await _collection.Find(filter).Project<EmployeeEntity>(projection).ToListAsync();
      return results.Select(e => e.Id).ToList();
    }

    public async Task ClearAllAsync() => await _collection.DeleteManyAsync(_ => true);

    public async Task<List<EmployeeEntity>> GetAllAsync()
    {
      return await _collection.Find(x => x.IsDeleted == false).ToListAsync();
    }

    // OPT-3: Direct DB filter for manager's team
    public async Task<List<EmployeeEntity>> GetByManagerIdAsync(string managerId)
    {
      var filter = Builders<EmployeeEntity>.Filter.And(
          Builders<EmployeeEntity>.Filter.Ne(x => x.IsDeleted, true),
          Builders<EmployeeEntity>.Filter.Eq("JobDetails.ManagerId", managerId)
      );
      return await _collection.Find(filter).ToListAsync();
    }

    // IMP-1: Check references before delete
    public async Task<bool> ExistsByDepartmentIdAsync(string departmentId) =>
        await _collection.Find(x => x.IsDeleted != true && x.JobDetails != null && x.JobDetails.DepartmentId == departmentId).AnyAsync();

    public async Task<bool> ExistsByPositionIdAsync(string positionId) =>
        await _collection.Find(x => x.IsDeleted != true && x.JobDetails != null && x.JobDetails.PositionId == positionId).AnyAsync();
  }
}
