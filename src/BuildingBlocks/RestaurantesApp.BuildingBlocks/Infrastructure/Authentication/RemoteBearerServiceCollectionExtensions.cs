using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace RestaurantesApp.BuildingBlocks.Infrastructure.Authentication;

public static class RemoteBearerServiceCollectionExtensions
{
    public static IServiceCollection AddRemoteBearerAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RemoteBearerOptions>(configuration.GetSection(RemoteBearerOptions.SectionName));
        services.AddHttpClient("identity");
        services.AddAuthentication("Bearer")
            .AddScheme<AuthenticationSchemeOptions, RemoteBearerAuthenticationHandler>("Bearer", _ => { });
        return services;
    }
}
