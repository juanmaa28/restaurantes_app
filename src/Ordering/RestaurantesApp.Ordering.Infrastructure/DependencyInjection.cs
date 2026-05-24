using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.IntegrationEvents;
using RestaurantesApp.Ordering.Application.Abstractions;
using RestaurantesApp.Ordering.Infrastructure.Clients;
using RestaurantesApp.Ordering.Infrastructure.IntegrationEventHandlers;
using RestaurantesApp.Ordering.Infrastructure.Persistence;

namespace RestaurantesApp.Ordering.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrderingInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<InMemoryOrderRepository>();
        services.AddSingleton<IOrderRepository>(sp => sp.GetRequiredService<InMemoryOrderRepository>());
        services.AddScoped<ICatalogClient, InMemoryCatalogClient>();

        services.AddScoped<IIntegrationEventHandler<DeliveryPickedUpIntegrationEvent>,
            DeliveryPickedUpIntegrationEventHandler>();
        services.AddScoped<IIntegrationEventHandler<DeliveryCompletedIntegrationEvent>,
            DeliveryCompletedIntegrationEventHandler>();

        return services;
    }

    /// <summary>
    /// Registers Ordering infrastructure for the standalone (microservice) host:
    /// uses HttpCatalogClient over HTTP instead of in-process repository access.
    /// </summary>
    public static IServiceCollection AddOrderingInfrastructureStandalone(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<InMemoryOrderRepository>();
        services.AddSingleton<IOrderRepository>(sp => sp.GetRequiredService<InMemoryOrderRepository>());

        var catalogBaseUrl = configuration["Services:Catalog"] ?? "http://catalog-api:8081";
        services.AddHttpClient<ICatalogClient, HttpCatalogClient>(client =>
        {
            client.BaseAddress = new Uri(catalogBaseUrl);
        });

        services.AddScoped<IIntegrationEventHandler<DeliveryPickedUpIntegrationEvent>,
            DeliveryPickedUpIntegrationEventHandler>();
        services.AddScoped<IIntegrationEventHandler<DeliveryCompletedIntegrationEvent>,
            DeliveryCompletedIntegrationEventHandler>();

        return services;
    }
}
