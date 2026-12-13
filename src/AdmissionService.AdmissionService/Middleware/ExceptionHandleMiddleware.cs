using AdmissionService.AdmissionService.DTOs;
using AdmissionService.AdmissionService.Exceptions;

namespace AdmissionService.AdmissionService.Middleware;

public class ExceptionHandleMiddleware(RequestDelegate next, ILogger<ExceptionHandleMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        context.Response.StatusCode = exception switch
        {
            EntityNotFoundException => StatusCodes.Status404NotFound,
            ValidationException => StatusCodes.Status400BadRequest,
            ForbiddenException => StatusCodes.Status403Forbidden,
            ConflictException => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };

        var message = exception is EntityNotFoundException or ValidationException
                      or ForbiddenException or ConflictException
            ? exception.Message
            : "An unexpected error occurred";

        if (context.Response.StatusCode == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception");

        await context.Response.WriteAsJsonAsync(new ErrorResponse { Message = message });
    }
}
