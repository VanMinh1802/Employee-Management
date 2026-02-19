namespace Employee.Domain.Constants
{
  public static class ErrorCodes
  {
    // -----------------------------------------------------
    // PHẦN 1: MÃ LỖI CHUNG (Dùng cho toàn hệ thống)
    // Những cái này không phụ thuộc vào Entity nào cả
    // -----------------------------------------------------
    public const string InternalError = "SYS_INTERNAL_ERROR";
    public const string Unauthorized = "AUTH_UNAUTHORIZED";
    public const string Forbidden = "AUTH_FORBIDDEN";
    public const string InvalidData = "VAL_INVALID_INPUT";
    public const string SystemLocked = "SYS_LOCKED";
    public const string UnlinkedAccount = "AUTH_UNLINKED_ACCOUNT";

    // -----------------------------------------------------
    // PHẦN 2: MÃ LỖI ĐỘNG (GENERIC) - ĐÂY LÀ CÁI BẠN CẦN
    // Thay vì khai báo EmployeeNotFound, ContractNotFound...
    // Ta viết hàm sinh ra chúng.
    // -----------------------------------------------------

    /// <summary>
    /// Tạo mã lỗi Not Found. VD: NotFound("EMP") => "EMP_NOT_FOUND"
    /// </summary>
    public static string NotFound(string prefix) => $"{prefix.ToUpper()}_NOT_FOUND";

    /// <summary>
    /// Tạo mã lỗi Trùng lặp. VD: Conflict("EMP_CODE") => "EMP_CODE_EXIST"
    /// </summary>
    public static string Conflict(string prefix) => $"{prefix.ToUpper()}_EXIST";

    /// <summary>
    /// Tạo mã lỗi Conflict ngày tháng. VD: "CONTRACT_DATE_CONFLICT"
    /// </summary>
    public static string DateConflict(string prefix) => $"{prefix.ToUpper()}_DATE_CONFLICT";

    /// <summary>
    /// Tạo mã lỗi Bị khóa. VD: "PAYROLL_LOCKED"
    /// </summary>
    public static string Locked(string prefix) => $"{prefix.ToUpper()}_LOCKED";

    /// <summary>
    /// Tạo mã lỗi Dữ liệu không hợp lệ. VD: Invalid("EMAIL") => "EMAIL_INVALID" (400)
    /// </summary>
    public static string Invalid(string prefix) => $"{prefix.ToUpper()}_INVALID";

    /// <summary>
    /// Tạo mã lỗi Thiếu dữ liệu. VD: Missing("NAME") => "NAME_MISSING" (400)
    /// </summary>
    public static string Missing(string prefix) => $"{prefix.ToUpper()}_MISSING";

    /// <summary>
    /// Tạo mã lỗi Thao tác thất bại (Logic chung). VD: "PAYMENT_FAILED" (400)
    /// </summary>
    public static string Failed(string prefix) => $"{prefix.ToUpper()}_FAILED";
  }
}