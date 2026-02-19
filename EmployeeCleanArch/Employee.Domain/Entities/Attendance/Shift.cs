using Employee.Domain.Entities.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Employee.Domain.Entities.Attendance
{
    public class Shift : BaseEntity
    {
        public string Name { get; set; } = string.Empty; // Ca Sáng, Ca Chiều, Hành chính...
        public string Code { get; set; } = string.Empty; // S01, S02...

        // Thời gian bắt đầu và kết thúc (Lưu dưới dạng TimeSpan hoặc string "HH:mm")
        // Ở đây dùng TimeSpan để dễ tính toán
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }

        public TimeSpan BreakStartTime { get; set; }
        public TimeSpan BreakEndTime { get; set; }

        // Thời gian ân hạn (phút) - Grace Period
        public int GracePeriodMinutes { get; set; } = 15;

        // Có phải ca qua đêm không? (Nếu qua đêm thì EndTime < StartTime)
        public bool IsOvernight { get; set; } = false;

        // Tổng giờ công chuẩn của ca này (ví dụ 8h)
        // Có thể tính toán tự động: (EndTime - StartTime) - (BreakEndTime - BreakStartTime)
        public double StandardWorkingHours { get; set; }

        public string Description { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
