using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.Attendance;
using MongoDB.Driver;

namespace Employee.Infrastructure.Repositories.Attendance
{
  public class AttendanceRepository : IAttendanceRepository
  {
    private readonly IMongoCollection<AttendanceBucket> _collection;
    private readonly IMongoContext _context;

    public AttendanceRepository(IMongoContext context)
    {
      _context = context;
      _collection = _context.Database.GetCollection<AttendanceBucket>("attendance_buckets");
    }

    public async Task<AttendanceBucket?> GetByEmployeeAndMonthAsync(string employeeId, string month) =>
        await _collection.Find(x => x.EmployeeId == employeeId && x.Month == month && x.IsDeleted != true).FirstOrDefaultAsync();

    public async Task CreateAsync(AttendanceBucket bucket)
    {
      if (_context.Session != null)
        await _collection.InsertOneAsync(_context.Session, bucket);
      else
        await _collection.InsertOneAsync(bucket);
    }

    public async Task UpdateAsync(string id, AttendanceBucket bucket)
    {
      if (_context.Session != null)
        await _collection.ReplaceOneAsync(_context.Session, x => x.Id == id, bucket);
      else
        await _collection.ReplaceOneAsync(x => x.Id == id, bucket);
    }

    public async Task<IEnumerable<AttendanceBucket>> GetByMonthAsync(string month) =>
        await _collection.Find(x => x.Month == month && x.IsDeleted != true).ToListAsync();

    public async Task DeleteAsync(string id)
    {
      var update = Builders<AttendanceBucket>.Update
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

    public async Task<IEnumerable<AttendanceBucket>> GetByMonthsAsync(IEnumerable<string> months)
    {
      var filter = Builders<AttendanceBucket>.Filter.In(x => x.Month, months) &
                   Builders<AttendanceBucket>.Filter.Ne(x => x.IsDeleted, true);
      return await _collection.Find(filter).ToListAsync();
    }
  }
}
