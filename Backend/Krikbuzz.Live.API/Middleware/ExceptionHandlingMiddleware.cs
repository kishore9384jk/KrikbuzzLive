using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Krikbuzz.Live.API.Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try { await next(context); }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var (status, detail) = ex switch
            {
                AppException a => (a.Status, a.Message),
                DbUpdateException => (409, "The change conflicts with existing data."),
                _ => (500, "An unexpected error occurred.")
            };
            if (status == 500) logger.LogError(ex, "Unhandled error on {Path}", context.Request.Path);
            else logger.LogInformation("Request to {Path} failed with {Status}", context.Request.Path, status);
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(
                new ProblemDetails { Status = status, Detail = detail, Title = "Request failed" },
                options: null, contentType: "application/problem+json", context.RequestAborted);
        }
    }
}

public class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        var h = context.Response.Headers;
        var path = context.Request.Path;

        h["X-Content-Type-Options"] = "nosniff";
        h["X-Frame-Options"] = "DENY";
        h["Referrer-Policy"] = "no-referrer";

        if (!path.StartsWithSegments("/swagger"))
        {
            var isApi =
                path.StartsWithSegments("/api") ||
                path.StartsWithSegments("/hubs") ||
                path.StartsWithSegments("/ws") ||
                path.StartsWithSegments("/.well-known");

            h["Content-Security-Policy"] = isApi
                ? "default-src 'none'; frame-ancestors 'none'"
                : "default-src 'none'; " +
                  "script-src 'self'; " +
                  "style-src 'self' 'unsafe-inline'; " +
                  "img-src 'self' data: blob:; " +
                  "font-src 'self' data:; " +
                  "connect-src 'self' wss://krikbuzz-live-v2-abffcgctgtamh8gh.koreacentral-01.azurewebsites.net; " +
                  "manifest-src 'self'; " +
                  "worker-src 'self'; " +
                  "object-src 'none'; " +
                  "base-uri 'self'; " +
                  "form-action 'self'; " +
                  "frame-ancestors 'none';";
        }

        if (path.StartsWithSegments("/api/auth"))
            h["Cache-Control"] = "no-store";

        return next(context);
    }
}