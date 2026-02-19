using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Models;
using Employee.Domain.Entities.HumanResource;
using MongoDB.Driver;

namespace Employee.Infrastructure.Repositories.HumanResource
{
  public class ContractRepository : IContractRepository
  {
    private readonly IMongoCollection<ContractEntity> _collection;
    private readonly IMongoContext _context;

    public ContractRepository(IMongoContext context)
    {
      _context = context;
      _collection = _context.Database.GetCollection<ContractEntity>("contracts");
    }

    public async Task<ContractEntity?> GetByIdAsync(string id) =>
        await _collection.Find(x => x.Id == id && x.IsDeleted != true).FirstOrDefaultAsync();

    public async Task<List<ContractEntity>> GetByEmployeeIdAsync(string employeeId) =>
        await _collection.Find(x => x.EmployeeId == employeeId && x.IsDeleted != true).ToListAsync();

    public async Task CreateAsync(ContractEntity contract)
    {
      if (_context.Session != null)
        await _collection.InsertOneAsync(_context.Session, contract);
      else
        await _collection.InsertOneAsync(contract);
    }

    public async Task UpdateAsync(string id, ContractEntity contract)
    {
      if (_context.Session != null)
        await _collection.ReplaceOneAsync(_context.Session, x => x.Id == id, contract);
      else
        await _collection.ReplaceOneAsync(x => x.Id == id, contract);
    }

    public async Task DeleteAsync(string id)
    {
      var update = Builders<ContractEntity>.Update
          .Set(x => x.IsDeleted, true)
          .Set(x => x.UpdatedAt, DateTime.UtcNow);

      if (_context.Session != null)
        await _collection.UpdateOneAsync(_context.Session, x => x.Id == id, update);
      else
        await _collection.UpdateOneAsync(x => x.Id == id, update);
    }

    public async Task<List<ContractSalaryProjection>> GetActiveSalaryInfoAsync()
    {
      var filter = Builders<ContractEntity>.Filter.Eq(c => c.Status, "Active");
      var projection = Builders<ContractEntity>.Projection
        .Include(c => c.EmployeeId)
        .Include(c => c.Status)
        .Include("Salary.BasicSalary")
        .Include("Salary.TransportAllowance")
        .Include("Salary.LunchAllowance");

      var results = await _collection
        .Find(filter)
        .Project<ContractEntity>(projection)
        .ToListAsync();

      return results.Select(c => new ContractSalaryProjection
      {
        EmployeeId = c.EmployeeId,
        Status = c.Status,
        BasicSalary = c.Salary?.BasicSalary ?? 0,
        TransportAllowance = c.Salary?.TransportAllowance ?? 0,
        LunchAllowance = c.Salary?.LunchAllowance ?? 0
      }).ToList();
    }

    public async Task<PagedResult<ContractEntity>> GetPagedAsync(PaginationParams pagination)
    {
      var filter = Builders<ContractEntity>.Filter.Eq(x => x.IsDeleted, false);
      var totalCount = await _collection.CountDocumentsAsync(filter);
      var query = _collection.Find(filter);

      if (!string.IsNullOrEmpty(pagination.SortBy))
      {
        var sortDefinition = pagination.IsDescending.GetValueOrDefault()
            ? Builders<ContractEntity>.Sort.Descending(pagination.SortBy)
            : Builders<ContractEntity>.Sort.Ascending(pagination.SortBy);
        query = query.Sort(sortDefinition);
      }
      else
      {
        query = query.Sort(Builders<ContractEntity>.Sort.Descending(x => x.StartDate));
      }

      var items = await query
          .Skip((pagination.PageNumber.GetValueOrDefault(1) - 1) * pagination.PageSize.GetValueOrDefault(20))
          .Limit(pagination.PageSize.GetValueOrDefault(20))
          .ToListAsync();

      return new PagedResult<ContractEntity>
      {
        Items = items,
        TotalCount = (int)totalCount,
        PageNumber = pagination.PageNumber.GetValueOrDefault(1),
        PageSize = pagination.PageSize.GetValueOrDefault(20)
      };
    }

    public async Task<bool> ExistsOverlapAsync(string employeeId, DateTime startDate, DateTime? endDate, List<string>? excludedIds = null)
    {
      var s2 = startDate;
      var e2 = endDate ?? DateTime.MaxValue;
      var filterBuilder = Builders<ContractEntity>.Filter;

      var filters = new List<FilterDefinition<ContractEntity>>
      {
          filterBuilder.Eq(x => x.IsDeleted, false),
          filterBuilder.Eq(x => x.EmployeeId, employeeId),
          filterBuilder.Ne(x => x.Status, "Terminated"),
          filterBuilder.Lte(x => x.StartDate, e2),
          filterBuilder.Or(
              filterBuilder.Eq(x => x.EndDate, null),
              filterBuilder.Gte(x => x.EndDate, s2)
          )
      };

      if (excludedIds != null && excludedIds.Any())
      {
        filters.Add(filterBuilder.Nin(x => x.Id, excludedIds));
      }

      var filter = filterBuilder.And(filters);
      return await _collection.Find(filter).AnyAsync();
    }

    public async Task ClearAllAsync() => await _collection.DeleteManyAsync(_ => true);

    public async Task<List<ContractEntity>> GetExpiredActiveContractsAsync(DateTime currentDate)
    {
      var filter = Builders<ContractEntity>.Filter.And(
          Builders<ContractEntity>.Filter.Eq(x => x.IsDeleted, false),
          Builders<ContractEntity>.Filter.Eq(x => x.Status, "Active"),
          Builders<ContractEntity>.Filter.Lt(x => x.EndDate, currentDate)
      );

      return await _collection.Find(filter).ToListAsync();
    }

    public async Task DeleteByEmployeeIdAsync(string employeeId) =>
        await _collection.DeleteManyAsync(x => x.EmployeeId == employeeId);
  }
}
