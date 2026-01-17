using EmployeeManagementApi.Wrappers;
using System.Net;//Dung de lay ma loi HTTP (400, 404, 500, etc.)
using System.Text.Json;//Dung de chuyen doi doi tuong sang JSON


namespace EmployeeManagementApi.Middleware
{
    public class ExceptionMiddleware
    {
        //RequestDelegate la mot con tro tro toi nguoi xu ly tiep theo trong han doi
        private readonly RequestDelegate _next;

        //Ilogger dung de khi lai loi xay ra console de debug
        private readonly ILogger<ExceptionMiddleware> _logger;

        public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        //Ham nay se tu dong duoc goi khi co mot request bay vao day
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                //cho qua va di tiep vao controller
                await _next(context);
            }
            catch (Exception ex)
            {
                //Neu co loi xay ra thi  nhay vao day
                //ghi log
                _logger.LogError(ex, ex.Message);

                //chuan bi noi dung tra loi ve cho frontend
                context.Response.ContentType = "application/json";
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

                //tao noi dung tra ve
                var response = new ApiResponse<string>(
                 message: "Lỗi hệ thống rồi! (Middleware bắt được)",
                  statusCode: context.Response.StatusCode,
                 errors: new List<string> { ex.Message } // Hoặc ex.StackTrace nếu dev
                );

                //Bien doi doi tuong response thanh JSON chu thuong (Camel Case)
                var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
                var json = JsonSerializer.Serialize(response, jsonOptions);

                //gui noi dung ve cho client
                await context.Response.WriteAsync(json);
            }
        }
    }
}
