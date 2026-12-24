using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace MatchMaking.Api;

public sealed class ExceptionMiddleware(ILogger<ExceptionMiddleware> logger) : IFunctionsWorkerMiddleware
{
    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (AppException ex)
        {
            logger.LogWarning(ex, "Application error {Code}", ex.Code);
            var httpContext = context.GetHttpContext();
            if (httpContext is null) throw;
            httpContext.Response.StatusCode = ex.StatusCode;
            httpContext.Response.ContentType = "application/json";
            await JsonSerializer.SerializeAsync(
                httpContext.Response.Body,
                new ErrorResponse(new ErrorEnvelope(ex.Code, ex.Message, ex.Details)),
                cancellationToken: httpContext.RequestAborted);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled function error");
            var httpContext = context.GetHttpContext();
            if (httpContext is null) throw;
            httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
            httpContext.Response.ContentType = "application/json";
            await JsonSerializer.SerializeAsync(
                httpContext.Response.Body,
                new ErrorResponse(new ErrorEnvelope("INTERNAL_ERROR", "An unexpected error occurred.")),
                cancellationToken: httpContext.RequestAborted);
        }
    }
}
