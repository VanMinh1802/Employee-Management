using System;

namespace Employee.Domain.Entities.Common
{
  public abstract class BaseEntity
  {
    // [TEST] Intentional syntax error to test CI pipeline
    public string BrokenField = ;  // ← Lỗi cú pháp! Thiếu giá trị

    public string Id { get; set; } = null!;

    public bool IsDeleted { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public int Version { get; set; } = 1;
  }
}