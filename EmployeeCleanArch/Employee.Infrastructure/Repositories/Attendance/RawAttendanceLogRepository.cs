using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.Attendance;
using MongoDB.Driver;

namespace Employee.Infrastructure.Repositories.Attendance
{
  public class RawAttendanceLogRepository : IRawAttendanceLogRepository
  {
    private readonly IMongoCollection<RawAttendanceLog> _collection;
    private readonly IMongoContext _context;

    public RawAttendanceLogRepository(IMongoContext context)
    {
      _context = context;
      _collection = _context.Database.GetCollection<RawAttendanceLog>("raw_attendance_logs");

      // Indexing
      var indexKeys = Builders<RawAttendanceLog>.IndexKeys
          .Ascending(x => x.IsProcessed)
          .Ascending(x => x.Timestamp);
      _collection.Indexes.CreateOne(new CreateIndexModel<RawAttendanceLog>(indexKeys));
    }

    public async Task CreateAsync(RawAttendanceLog log)
    {
      if (_context.Session != null)
        await _collection.InsertOneAsync(_context.Session, log);
      else
        await _collection.InsertOneAsync(log);
    }

    public async Task<List<RawAttendanceLog>> GetAndLockUnprocessedLogsAsync(int batchSize = 100)
    {
      var filter = Builders<RawAttendanceLog>.Filter.And(
          Builders<RawAttendanceLog>.Filter.Eq(x => x.IsProcessed, false),
          Builders<RawAttendanceLog>.Filter.Ne(x => x.ProcessingError, "PROCESSING")
      );

      var logs = await _collection.Find(filter)
          .Limit(batchSize)
          .ToListAsync();

      if (!logs.Any()) return logs;

      var ids = logs.Select(x => x.Id).ToList();
      var lockFilter = Builders<RawAttendanceLog>.Filter.In(x => x.Id, ids);
      var update = Builders<RawAttendanceLog>.Update
          .Set(x => x.ProcessingError, "PROCESSING")
          .Set(x => x.UpdatedAt, DateTime.UtcNow);

      if (_context.Session != null)
        await _collection.UpdateManyAsync(_context.Session, lockFilter, update);
      else
        await _collection.UpdateManyAsync(lockFilter, update);

      return logs;
    }

    public async Task MarkAsProcessedAsync(string id)
    {
      var update = Builders<RawAttendanceLog>.Update
          .Set(x => x.IsProcessed, true)
          .Set(x => x.ProcessingError, "DONE")
          .Set(x => x.UpdatedAt, DateTime.UtcNow);

      if (_context.Session != null)
        await _collection.UpdateOneAsync(_context.Session, x => x.Id == id, update);
      else
        await _collection.UpdateOneAsync(x => x.Id == id, update);
    }

    public async Task MarkAsErrorAsync(string id, string error)
    {
      var update = Builders<RawAttendanceLog>.Update
          .Set(x => x.IsProcessed, false)
          .Set(x => x.ProcessingError, error)
          .Set(x => x.UpdatedAt, DateTime.UtcNow);

      if (_context.Session != null)
        await _collection.UpdateOneAsync(_context.Session, x => x.Id == id, update);
      else
        await _collection.UpdateOneAsync(x => x.Id == id, update);
    }

    public async Task<RawAttendanceLog?> GetLatestLogAsync(string employeeId)
    {
      return await _collection.Find(x => x.EmployeeId == employeeId)
          .SortByDescending(x => x.Timestamp)
          .FirstOrDefaultAsync();
    }

    public async Task ClearAllAsync() => await _collection.DeleteManyAsync(_ => true);
  }
}
