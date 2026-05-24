using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Identity.Application.Abstractions;
using RestaurantesApp.Identity.Infrastructure.Auth;
using RestaurantesApp.Identity.Infrastructure.Authentication;
using RestaurantesApp.Identity.Infrastructure.Crypto;
using RestaurantesApp.Identity.Infrastructure.Persistence;
using RestaurantesApp.Identity.Infrastructure.Tokens;

namespace RestaurantesApp.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<InMemoryUserRepository>();
        services.AddSingleton<IUserRepository>(sp => sp.GetRequiredService<InMemoryUserRepository>());

        services.AddSingleton<ITokenStore, InMemoryTokenStore>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, RealCurrentUserService>();

        services.AddAuthentication("Bearer")
            .AddScheme<AuthenticationSchemeOptions, BearerTokenAuthenticationHandler>("Bearer", _ => { });

        return services;
    }
}
