using System.Globalization;
using System.Threading.RateLimiting;
using DotaStats.Application.Player;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;

namespace DotaStats.MVC;

public static class RequestProtection
{
    public const string DataPolicy = "data";

    private static readonly string ContentSecurityPolicy =
        "default-src 'self'; base-uri 'none'; object-src 'none'; frame-ancestors 'none'; " +
        "form-action 'self'; script-src 'self'; style-src 'self'; " +
        "img-src 'self' data: https://cdn.cloudflare.steamstatic.com " +
        string.Join(' ', SteamAvatar.Hosts.Select(host => $"https://{host}"));

    public static void AddRequestProtection(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);
        services.Configure<FormOptions>(options =>
        {
            options.ValueCountLimit = 16;
            options.KeyLengthLimit = 128;
            options.ValueLengthLimit = 1024;
            options.MultipartBodyLengthLimit = 16 * 1024;
        });

        var readLimit = configuration.GetValue("RateLimits:ReadsPerMinute", 60);
        var writeLimit = configuration.GetValue("RateLimits:PostsPerMinute", 10);
        if (readLimit <= 0 || writeLimit <= 0)
            throw new InvalidOperationException("Limity żądań muszą być dodatnie.");

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (rejection, cancellationToken) =>
            {
                var response = rejection.HttpContext.Response;
                if (rejection.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
                    response.Headers.RetryAfter = Math.Ceiling(retry.TotalSeconds).ToString(CultureInfo.InvariantCulture);

                response.ContentType = "text/plain; charset=utf-8";
                await response.WriteAsync("Zbyt wiele żądań. Spróbuj ponownie za chwilę.", cancellationToken);
            };
            options.AddPolicy(DataPolicy, context =>
            {
                var address = context.Connection.RemoteIpAddress;
                if (address?.IsIPv4MappedToIPv6 == true)
                    address = address.MapToIPv4();

                var isPost = HttpMethods.IsPost(context.Request.Method);
                return RateLimitPartition.GetFixedWindowLimiter((address, isPost), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = isPost ? writeLimit : readLimit,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                });
            });
        });
    }

    public static void UseSecurityHeaders(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.ContentSecurityPolicy = ContentSecurityPolicy;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                return Task.CompletedTask;
            });
            await next(context);
        });
    }
}
