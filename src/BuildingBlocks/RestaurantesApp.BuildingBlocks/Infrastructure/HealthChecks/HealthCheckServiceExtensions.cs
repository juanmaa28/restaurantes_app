using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace RestaurantesApp.BuildingBlocks.Infrastructure.HealthChecks;

public static class HealthCheckServiceExtensions
{
    public static IServiceCollection AddRestaurantesHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks();
        return services;
    }

    public static IEndpointRouteBuilder MapRestaurantesHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
        {
            Predicate = _ => false, // liveness: process is up
            ResponseWriter = WriteSimple,
        });

        endpoints.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
        {
            Predicate = _ => true, // readiness: all checks
            ResponseWriter = WriteSimple,
        });

        return endpoints;
    }

    private static Task WriteSimple(HttpContext ctx, HealthReport report)
    {
        ctx.Response.ContentType = "application/json";
        var payload = $"{{\"status\":\"{report.Status}\",\"durationMs\":{report.TotalDuration.TotalMilliseconds:F0}}}";
        return ctx.Response.WriteAsync(payload);
    }
}
