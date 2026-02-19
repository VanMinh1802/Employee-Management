using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.Common;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Linq;

namespace Employee.Infrastructure.Repositories.Common
{
  public class SystemSettingRepository : ISystemSettingRepository
  {
    private readonly IMongoCollection<SystemSetting> _collection;

    public SystemSettingRepository(IMongoDatabase database)
    {
      _collection = database.GetCollection<SystemSetting>("system_settings");
    }

    public async Task<SystemSetting?> GetByKeyAsync(string key)
    {
      return await _collection.Find(x => x.Key == key).FirstOrDefaultAsync();
    }

    public async Task<Dictionary<string, string>> GetByKeysAsync(IEnumerable<string> keys)
    {
      var filter = Builders<SystemSetting>.Filter.In(x => x.Key, keys);
      var results = await _collection.Find(filter)
          .Project(x => new { x.Key, x.Value })
          .ToListAsync();
      return results.ToDictionary(x => x.Key, x => x.Value);
    }

    public async Task<IEnumerable<SystemSetting>> GetByGroupAsync(string group)
    {
      return await _collection.Find(x => x.Group == group).ToListAsync();
    }

    public async Task<IEnumerable<SystemSetting>> GetAllAsync()
    {
      return await _collection.Find(_ => true).ToListAsync();
    }

    public async Task UpsertAsync(SystemSetting setting)
    {
      var filter = Builders<SystemSetting>.Filter.Eq(x => x.Key, setting.Key);
      var update = Builders<SystemSetting>.Update
          .Set(x => x.Value, setting.Value)
          .Set(x => x.Description, setting.Description)
          .Set(x => x.Group, setting.Group)
          .SetOnInsert(x => x.CreatedAt, DateTime.UtcNow)
          .SetOnInsert(x => x.IsDeleted, false)
          .SetOnInsert(x => x.Version, 1);

      await _collection.UpdateOneAsync(filter, update, new UpdateOptions { IsUpsert = true });
    }

    public async Task CreateAsync(SystemSetting setting)
    {
      await _collection.InsertOneAsync(setting);
    }

    public async Task ClearAllAsync()
    {
      await _collection.DeleteManyAsync(_ => true);
    }
  }
}
