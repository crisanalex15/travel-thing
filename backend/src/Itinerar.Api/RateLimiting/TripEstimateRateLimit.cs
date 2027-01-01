using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Itinerar.Api.RateLimiting;

/// <summary>Limita de calcule pe IP (design, decizia 7): apelurile Google se plătesc.</summary>
public sealed class TripEstimateRateLimitOptions
{
    public const string SectionName = "RateLimiting:TripEstimate";

    [Range(1, 10_000)]
    public int PermitLimit { get; set; } = 30;

    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan Window { get; set; } = TimeSpan.FromHours(1);
}

public static class TripEstimateRateLimit
{
    public const string PolicyName = "trip-estimate";

    public static IServiceCollection AddTripEstimateRateLimit(this IServiceCollection services)
    {
        services.AddOptions<TripEstimateRateLimitOptions>()
            .BindConfiguration(TripEstimateRateLimitOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddRateLimiter(limiter =>
        {
            limiter.AddPolicy(PolicyName, context =>
            {
                var options = context.RequestServices.GetRequiredService<IOptions<TripEstimateRateLimitOptions>>().Value;
                var ip = context.Connection.RemoteIpAddress?.ToString() ?? "necunoscut";
                return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = options.PermitLimit,
                    Window = options.Window,
                    QueueLimit = 0,
                });
            });

            limiter.OnRejected = async (rejected, cancellationToken) =>
            {
                var http = rejected.HttpContext;
                http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                var seconds = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
                    ? (int)Math.Ceiling(retryAfter.TotalSeconds)
                    : (int)http.RequestServices.GetRequiredService<IOptions<TripEstimateRateLimitOptions>>().Value.Window.TotalSeconds;
                http.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);

                var problems = http.RequestServices.GetRequiredService<IProblemDetailsService>();
                await problems.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = http,
                    ProblemDetails = new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Prea multe calcule într-un timp scurt. Încearcă din nou mai târziu.",
                        Extensions = { ["retryAfterSeconds"] = seconds },
                    },
                });
            };
        });

        return services;
    }
}
