using System;

namespace Employee.Domain.Entities.Common
{
  public abstract class BaseEntity
  {
    // Trong Domain chúng ta dùng string. 
    // File MongoDbConfig ở Infrastructure sẽ tự lo việc map sang ObjectId.
    public string Id { get; set; } = null!;

    public bool IsDeleted { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public int Version { get; set; } = 1;
  }
}