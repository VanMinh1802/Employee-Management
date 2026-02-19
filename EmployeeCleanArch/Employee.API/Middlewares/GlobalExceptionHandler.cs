using Employee.Application.Common.Wrappers;
using Employee.API.Common;
using Employee.Domain.Constants;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Employee.API.Middlewares
{
  public class GlobalExceptionHandler : IExceptionHandler
  {
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
      _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
      _logger.LogError(exception, "Unhandled exception occurred: {Message}", exception.Message);

      // 1. Determine Error Code and Status
      var (statusCode, errorCode, title, errors) = exception switch
      {
        Employee.Application.Common.Exceptions.NotFoundException =>
            (StatusCodes.Status404NotFound, ErrorCodes.NotFound("DATA"), "Resource not found", null),

        Employee.Application.Common.Exceptions.ValidationException valEx =>
            (StatusCodes.Status400BadRequest, ErrorCodes.InvalidData, "Validation failed", valEx.Errors),

        Employee.Application.Common.Exceptions.ConflictException =>
            (StatusCodes.Status409Conflict, ErrorCodes.Conflict("DATA"), "Data conflict", null),

        Employee.Application.Common.Exceptions.ConcurrencyException =>
            (StatusCodes.Status409Conflict, "CONCURRENCY_ERROR", "Data has been modified by another user", null),

        // M1-FIX: Handle BusinessRuleViolationException → 422
        Employee.Application.Common.Exceptions.BusinessRuleViolationException =>
            (StatusCodes.Status422UnprocessableEntity, "BUSINESS_RULE_VIOLATION", "Business rule violated", null),

        UnauthorizedAccessException =>
            (StatusCodes.Status401Unauthorized, ErrorCodes.Unauthorized, "Unauthorized access", null),

        _ => (StatusCodes.Status500InternalServerError, ErrorCodes.InternalError, "Internal system error", null)
      };

      // 2. Create Unified ApiResponse
      var response = ApiResponse<object?>.FailResult(errorCode, exception.Message, errors);

      // 3. Set Response Header & Body
      httpContext.Response.StatusCode = statusCode;
      httpContext.Response.ContentType = "application/json";
      await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);

      return true;
    }
  }
}
