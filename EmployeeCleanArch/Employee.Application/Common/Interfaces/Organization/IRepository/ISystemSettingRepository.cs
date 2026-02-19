using Employee.Domain.Entities.Common;
using System.Collections.Generic;

namespace Employee.Application.Common.Interfaces.Organization.IRepository
{
  public interface ISystemSettingRepository
  {
    Task<SystemSetting?> GetByKeyAsync(string key);
    Task<Dictionary<string, string>> GetByKeysAsync(IEnumerable<string> keys);
    Task<IEnumerable<SystemSetting>> GetByGroupAsync(string group);
    Task<IEnumerable<SystemSetting>> GetAllAsync();
    Task UpsertAsync(SystemSetting setting);
    Task CreateAsync(SystemSetting setting);
    Task ClearAllAsync();
  }
}
