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
        h["X-Content-Type-Options"] = "nosniff";
        h["X-Frame-Options"] = "DENY";
        h["Referrer-Policy"] = "no-referrer";
        if (!context.Request.Path.StartsWithSegments("/swagger"))
            h["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
        if (context.Request.Path.StartsWithSegments("/api/auth"))
            h["Cache-Control"] = "no-store";
        return next(context);
    }
}
