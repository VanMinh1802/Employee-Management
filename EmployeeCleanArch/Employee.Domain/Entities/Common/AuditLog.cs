namespace Employee.Domain.Entities.Common
{
    public class AuditLog : BaseEntity
    {
        public string UserId { get; set; } = string.Empty;   // ID của người thao tác (Lấy từ Token)
        public string UserName { get; set; } = string.Empty; // Lưu luôn tên cho dễ truy vấn

        public string Action { get; set; } = string.Empty;   // Create, Update, Delete, Login...
        public string TableName { get; set; } = string.Empty;// Employees, Contracts...
        public string RecordId { get; set; } = string.Empty; // ID của bản ghi bị tác động

        // Lưu dưới dạng JSON string để linh hoạt
        public string? OldValues { get; set; }
        public string? NewValues { get; set; }
    }
}