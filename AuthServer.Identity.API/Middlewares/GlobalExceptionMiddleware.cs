using AuthServer.Identity.Application.Interfaces;
using AuthServer.Identity.Application.Wrappers;

namespace AuthServer.Identity.API.Middlewares;

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger,
    ITransientFaultDetector faultDetector)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Request failed. TraceId: {TraceId}", context.TraceIdentifier);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            var isConflict = faultDetector.IsConcurrencyOrSerializationConflict(exception);
            context.Response.StatusCode = isConflict ? StatusCodes.Status409Conflict : StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new ServiceResponse<string>(
                isConflict
                    ? "Kayıt başka bir işlem tarafından değiştirildi. Tekrar deneyin."
                    : $"İşlem tamamlanamadı. Referans: {context.TraceIdentifier}"));
        }
    }
}
