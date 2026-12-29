using System.Diagnostics;
using Serilog.Context;

namespace FlowerShop.Api.Middleware;

public class RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
        var requestPath = GetRequestPathForLogging(context.Request.Path);
        var queryString = requestPath.Contains("[REDACTED]", StringComparison.Ordinal)
            ? string.Empty
            : context.Request.QueryString.ToString();
        var userName = context.User.Identity?.IsAuthenticated == true
            ? context.User.Identity?.Name ?? "authenticated"
            : "anonymous";

        using (LogContext.PushProperty("TraceId", traceId))
        using (LogContext.PushProperty("RequestPath", requestPath))
        using (LogContext.PushProperty("RequestMethod", context.Request.Method))
        using (LogContext.PushProperty("UserName", userName))
        {
            logger.LogInformation(
                "HTTP request started {Method} {Path}{QueryString} ContentType={ContentType} ContentLength={ContentLength} User={UserName}",
                context.Request.Method,
                requestPath,
                queryString,
                context.Request.ContentType,
                context.Request.ContentLength,
                userName);

            try
            {
                await next(context);
                stopwatch.Stop();

                logger.LogInformation(
                    "HTTP response completed {Method} {Path}{QueryString} StatusCode={StatusCode} ElapsedMs={ElapsedMs} ResponseContentType={ResponseContentType} ResponseContentLength={ResponseContentLength}",
                    context.Request.Method,
                    requestPath,
                    queryString,
                    context.Response.StatusCode,
                    stopwatch.ElapsedMilliseconds,
                    context.Response.ContentType,
                    context.Response.ContentLength);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                logger.LogError(
                    ex,
                    "HTTP request failed {Method} {Path}{QueryString} ElapsedMs={ElapsedMs}",
                    context.Request.Method,
                    requestPath,
                    queryString,
                    stopwatch.ElapsedMilliseconds);
                throw;
            }
        }
    }

    private static string GetRequestPathForLogging(PathString path)
    {
        const string publicCardPath = "/api/public/greeting-cards/";
        var value = path.Value ?? string.Empty;
        return value.StartsWith(publicCardPath, StringComparison.OrdinalIgnoreCase)
            ? $"{publicCardPath}[REDACTED]"
            : value;
    }
}
