namespace EmployeeManagementApi.Wrappers
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public T? Data { get; set; }
        public List<string>? Errors { get; set; }
        public int StatusCode { get; set; }

        public ApiResponse() { }

        // Constructor cho trường hợp Thành Công
        public ApiResponse(T data, string message = "Success", int statusCode = 200)
        {
            Success = true;
            Message = message;
            Data = data;
            Errors = null;
            StatusCode = statusCode;
        }

        // Constructor cho trường hợp Thất Bại
        public ApiResponse(string message, int statusCode = 400, List<string>? errors = null)
        {
            Success = false;
            Message = message;
            Data = default;
            Errors = errors;
            StatusCode = statusCode;
        }
    }
}
