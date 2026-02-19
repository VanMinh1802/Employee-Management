using Employee.Domain.Entities.Common;

namespace Employee.Domain.Entities.Leave
{
    public class LeaveRequest : BaseEntity
    {
        public string EmployeeId { get; set; } = string.Empty; // Sẽ lấy tự động từ Token

        public string LeaveType { get; set; } = "Annual"; // Annual (Phép năm), Sick (Ốm), Unpaid (Không lương)

        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }

        public string Reason { get; set; } = string.Empty;

        // Trạng thái duyệt: Pending (Chờ), Approved (Duyệt), Rejected (Từ chối)
        public string Status { get; set; } = "Pending";

        public string? ManagerComment { get; set; } // Lý do từ chối hoặc ghi chú của sếp

        public string? ApprovedBy { get; set; }// ID của người duyệt (có thể null nếu chưa duyệt)
    }
}