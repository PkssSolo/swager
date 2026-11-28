using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace ProductCatalogApi.API.Middleware;

/// <summary>
/// Lightweight .NET 6 fixed-window rate limiter for authentication endpoints
/// (10 requests per minute per client IP), replacing .NET 7+ AddRateLimiter.
/// </summary>
public class AuthRateLimitMiddleware
{
    private const int PermitLimit = 10;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly HashSet<string> RateLimitedPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/api/auth/register",
        "/api/auth/login",
        "/api/auth/refresh-token"
    };

    private readonly RequestDelegate _next;
    private readonly ConcurrentDictionary<string, RateLimitEntry> _counters = new();

    public AuthRateLimitMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value;
        if (!HttpMethods.IsPost(context.Request.Method) ||
            string.IsNullOrEmpty(path) ||
            !RateLimitedPaths.Contains(path.TrimEnd('/')))
        {
            await _next(context);
            return;
        }

        var now = DateTime.UtcNow;
        CleanupExpiredEntriesIfNeeded(now);

        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var key = $"{ip}:{path.ToLowerInvariant()}";
        var entry = _counters.GetOrAdd(key, _ => new RateLimitEntry(now));

        bool allowed;
        int retryAfterSeconds = 0;

        lock (entry)
        {
            if (now - entry.WindowStart >= Window)
            {
                entry.WindowStart = now;
                entry.Count = 1;
                allowed = true;
            }
            else if (entry.Count < PermitLimit)
            {
                entry.Count++;
                allowed = true;
            }
            else
            {
                allowed = false;
                var remaining = Window - (now - entry.WindowStart);
                retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(remaining.TotalSeconds));
            }
        }

        if (!allowed)
        {
            context.Response.Headers["Retry-After"] = retryAfterSeconds.ToString();
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.ContentType = "application/problem+json";

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Too Many Requests",
                Detail = "Rate limit exceeded on authentication endpoint. Please try again in a minute.",
                Instance = context.Request.Path,
                Type = "https://httpstatuses.com/429"
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;

            await context.Response.WriteAsync(
                JsonSerializer.Serialize(problem, JsonOptions),
                context.RequestAborted);
            return;
        }

        await _next(context);
    }

    private void CleanupExpiredEntriesIfNeeded(DateTime now)
    {
        if (_counters.Count <= 1024)
        {
            return;
        }

        foreach (var pair in _counters)
        {
            if (now - pair.Value.WindowStart >= Window)
            {
                _counters.TryRemove(pair.Key, out _);
            }
        }
    }

    private sealed class RateLimitEntry
    {
        public RateLimitEntry(DateTime windowStart)
        {
            WindowStart = windowStart;
        }

        public DateTime WindowStart { get; set; }

        public int Count { get; set; }
    }
}
