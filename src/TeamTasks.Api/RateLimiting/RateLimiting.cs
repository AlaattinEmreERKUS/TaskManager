using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace TeamTasks.Api.RateLimiting;

public static class RateLimiting
{
    public const string PolicyName = "api";

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, int requestsPerMinute) =>
        services.AddRateLimiter(options =>
        {
            // X-User-Id doğrulanmadığı için sınır ona göre değil IP adresine göre tutulur;
            // yoksa başlığı değiştiren biri sınırı aşardı.
            options.AddPolicy(PolicyName, httpContext => RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = requestsPerMinute,
                    Window = TimeSpan.FromMinutes(1)
                }));

            options.OnRejected = WriteRejectionAsync;
        });

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;
        httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            httpContext.Response.Headers.RetryAfter =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);

        await httpContext.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Title = "Too Many Requests",
                Detail = "Çok fazla istek gönderildi. Retry-After başlığındaki süre kadar bekleyip yeniden deneyin.",
                Extensions = { ["code"] = "rate_limit_exceeded" }
            }
        });
    }
}
