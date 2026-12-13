using AdmissionService.DictionaryService.DTOs;
using AdmissionService.DictionaryService.Exceptions;

namespace AdmissionService.DictionaryService.Middlewares;

public class GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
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
            ForbiddenException => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError
        };

        var message = exception is EntityNotFoundException or EntityAlreadyExistsException
                      or ValidationException or ForbiddenException
            ? exception.Message
            : "An unexpected error occurred";

        if (context.Response.StatusCode == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception");

        await context.Response.WriteAsJsonAsync(new ErrorResponse { Message = message });
    }
}
