using Microsoft.Extensions.DependencyInjection;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.Catalog.Application.Abstractions;
using RestaurantesApp.Catalog.Infrastructure.Persistence;

namespace RestaurantesApp.Catalog.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCatalogInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<InMemoryRestaurantRepository>();
        services.AddSingleton<IRestaurantRepository>(sp => sp.GetRequiredService<InMemoryRestaurantRepository>());
        return services;
    }
}
