using Employee.Domain.Entities.Common;
using System;

namespace Employee.Domain.Entities.Attendance
{
    public class RawAttendanceLog : BaseEntity
    {
        public string EmployeeId { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        
        // Type: "CheckIn", "CheckOut", "Biometric" (if unknown)
        public string Type { get; set; } = "Biometric"; 
        
        public string DeviceId { get; set; } = string.Empty;
        
        // Trạng thái xử lý: True nếu đã được job quét và đưa vào AttendanceBucket
        public bool IsProcessed { get; set; } = false;
        
        public string? ProcessingError { get; set; } // Note lỗi nếu có
    }
}
