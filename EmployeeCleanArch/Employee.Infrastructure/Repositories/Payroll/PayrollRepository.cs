using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Models;
using Employee.Domain.Entities.Payroll;
using MongoDB.Driver;
using System.Collections.Generic;

namespace Employee.Infrastructure.Repositories.Payroll
{
  public class PayrollRepository : IPayrollRepository
  {
    private readonly IMongoCollection<PayrollEntity> _collection;
    private readonly IMongoContext _context;

    public PayrollRepository(IMongoContext context)
    {
      _context = context;
      _collection = _context.Database.GetCollection<PayrollEntity>("payrolls");
    }

    public async Task<PayrollEntity?> GetByEmployeeAndMonthAsync(string employeeId, string month) =>
        await _collection.Find(x => x.EmployeeId == employeeId && x.Month == month).FirstOrDefaultAsync();

    public async Task<List<PayrollEntity>> GetByMonthAsync(string month) =>
        await _collection.Find(x => x.Month == month).ToListAsync();

    // OPT-2: Batch fetch payrolls for multiple months in 1 query
    public async Task<List<PayrollEntity>> GetByMonthsAsync(IEnumerable<string> months)
    {
      var filter = Builders<PayrollEntity>.Filter.In(x => x.Month, months);
      return await _collection.Find(filter).ToListAsync();
    }

    public async Task<List<PayrollEntity>> GetByEmployeeIdAsync(string employeeId) =>
        await _collection.Find(x => x.EmployeeId == employeeId)
                         .SortByDescending(x => x.Month)
                         .ToListAsync();

    public async Task<PayrollEntity?> GetByIdAsync(string id)
    {
      return await _collection.Find(p => p.Id == id).FirstOrDefaultAsync();
    }

    public async Task CreateAsync(PayrollEntity payroll)
    {
      if (_context.Session != null)
        await _collection.InsertOneAsync(_context.Session, payroll);
      else
        await _collection.InsertOneAsync(payroll);
    }

    public async Task UpdateAsync(string id, PayrollEntity payroll)
    {
      if (_context.Session != null)
        await _collection.ReplaceOneAsync(_context.Session, x => x.Id == id, payroll);
      else
        await _collection.ReplaceOneAsync(x => x.Id == id, payroll);
    }

    public async Task<PagedResult<PayrollEntity>> GetPagedAsync(PaginationParams pagination)
    {
      var filter = Builders<PayrollEntity>.Filter.Empty;
      var totalCount = await _collection.CountDocumentsAsync(filter);
      var query = _collection.Find(filter);

      if (!string.IsNullOrEmpty(pagination.SortBy))
      {
        var sortDefinition = pagination.IsDescending.GetValueOrDefault()
          ? Builders<PayrollEntity>.Sort.Descending(pagination.SortBy)
          : Builders<PayrollEntity>.Sort.Ascending(pagination.SortBy);
        query = query.Sort(sortDefinition);
      }
      else
      {
        query = query.Sort(Builders<PayrollEntity>.Sort.Descending(x => x.Month));
      }

      var items = await query
        .Skip((pagination.PageNumber.GetValueOrDefault(1) - 1) * pagination.PageSize.GetValueOrDefault(20))
        .Limit(pagination.PageSize.GetValueOrDefault(20))
        .ToListAsync();

      return new PagedResult<PayrollEntity>
      {
        Items = items,
        TotalCount = (int)totalCount,
        PageNumber = pagination.PageNumber.GetValueOrDefault(1),
        PageSize = pagination.PageSize.GetValueOrDefault(20)
      };
    }

    public async Task<PagedResult<PayrollEntity>> GetByMonthPagedAsync(string month, PaginationParams pagination)
    {
      var filter = Builders<PayrollEntity>.Filter.Eq(x => x.Month, month);
      var totalCount = await _collection.CountDocumentsAsync(filter);
      var query = _collection.Find(filter);

      if (!string.IsNullOrEmpty(pagination.SortBy))
      {
        var sortDefinition = pagination.IsDescending.GetValueOrDefault()
          ? Builders<PayrollEntity>.Sort.Descending(pagination.SortBy)
          : Builders<PayrollEntity>.Sort.Ascending(pagination.SortBy);
        query = query.Sort(sortDefinition);
      }

      var items = await query
        .Skip((pagination.PageNumber.GetValueOrDefault(1) - 1) * pagination.PageSize.GetValueOrDefault(20))
        .Limit(pagination.PageSize.GetValueOrDefault(20))
        .ToListAsync();

      return new PagedResult<PayrollEntity>
      {
        Items = items,
        TotalCount = (int)totalCount,
        PageNumber = pagination.PageNumber.GetValueOrDefault(1),
        PageSize = pagination.PageSize.GetValueOrDefault(20)
      };
    }

    public async Task ClearAllAsync() => await _collection.DeleteManyAsync(_ => true);

    public async Task DeleteByEmployeeIdAsync(string employeeId) =>
        await _collection.DeleteManyAsync(x => x.EmployeeId == employeeId);
  }
}
