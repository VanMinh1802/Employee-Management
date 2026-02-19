using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.Common;
using MongoDB.Driver;
using Employee.Application.Common.Models;

namespace Employee.Infrastructure.Repositories.Common
{
  public class AuditLogRepository : IAuditLogRepository
  {
    private readonly IMongoCollection<AuditLog> _collection;

    public AuditLogRepository(IMongoDatabase database)
    {
      _collection = database.GetCollection<AuditLog>("audit_logs");
    }

    public async Task CreateAsync(AuditLog log)
    {
      await _collection.InsertOneAsync(log);
    }

    public async Task<List<AuditLog>> GetLogsAsync(int limit)
    {
      return await _collection.Find(_ => true)
                       .SortByDescending(x => x.CreatedAt)
                       .Limit(limit)
                       .ToListAsync();
    }

    public async Task<(List<AuditLog> Logs, long TotalCount)> GetLogsPagedAsync(PaginationParams pagination, DateTime? start, DateTime? end, string? userId, string? actionType)
    {
      var filterBuilder = Builders<AuditLog>.Filter;
      var filter = filterBuilder.Empty;

      if (start.HasValue)
        filter &= filterBuilder.Gte(x => x.CreatedAt, start.Value);

      if (end.HasValue)
        filter &= filterBuilder.Lte(x => x.CreatedAt, end.Value);

      if (!string.IsNullOrEmpty(userId))
        filter &= filterBuilder.Eq(x => x.UserId, userId);

      if (!string.IsNullOrEmpty(actionType))
        filter &= filterBuilder.Eq(x => x.Action, actionType);

      if (!string.IsNullOrEmpty(pagination.SearchTerm))
      {
        var search = pagination.SearchTerm.ToLower();
        filter &= filterBuilder.Or(
            filterBuilder.Regex(x => x.UserName, new MongoDB.Bson.BsonRegularExpression(search, "i")),
            filterBuilder.Regex(x => x.TableName, new MongoDB.Bson.BsonRegularExpression(search, "i")),
            filterBuilder.Regex(x => x.Action, new MongoDB.Bson.BsonRegularExpression(search, "i"))
        );
      }

      var totalCount = await _collection.CountDocumentsAsync(filter);

      var pageNumber = pagination.PageNumber ?? 1;
      var pageSize = pagination.PageSize ?? 20;

      var logs = await _collection.Find(filter)
                           .SortByDescending(x => x.CreatedAt)
                           .Skip((pageNumber - 1) * pageSize)
                           .Limit(pageSize)
                           .ToListAsync();

      return (logs, totalCount);
    }

    public async Task ClearAllAsync() => await _collection.DeleteManyAsync(_ => true);
  }
}
