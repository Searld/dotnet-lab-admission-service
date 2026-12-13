using AdmissionService.UserService.DTOs;
using AdmissionService.UserService.Exceptions;

namespace AdmissionService.UserService.Middleware;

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
            EntityAlreadyExistsException => StatusCodes.Status409Conflict,
            ValidationException => StatusCodes.Status400BadRequest,
            UnauthorizedException => StatusCodes.Status401Unauthorized,
            ForbiddenException => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError
        };

        var message = exception is EntityNotFoundException or EntityAlreadyExistsException
                      or ValidationException or UnauthorizedException or ForbiddenException
            ? exception.Message
            : "An unexpected error occurred";

        if (context.Response.StatusCode == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception");

        await context.Response.WriteAsJsonAsync(new ErrorResponse { Message = message });
    }
}
