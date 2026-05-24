using Microsoft.Extensions.DependencyInjection;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Application.IntegrationEvents;
using RestaurantesApp.Delivery.Application.IntegrationEventHandlers;
using RestaurantesApp.Delivery.Application.Services;
using RestaurantesApp.Delivery.Infrastructure.Persistence;
using RestaurantesApp.Delivery.Infrastructure.Routing;
using RestaurantesApp.Ordering.Application.IntegrationEvents;

namespace RestaurantesApp.Delivery.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddDeliveryInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<InMemoryCourierRepository>();
        services.AddSingleton<ICourierRepository>(sp => sp.GetRequiredService<InMemoryCourierRepository>());

        services.AddSingleton<InMemoryDeliveryRepository>();
        services.AddSingleton<IDeliveryRepository>(sp => sp.GetRequiredService<InMemoryDeliveryRepository>());

        services.AddSingleton<ICourierSelector, FifoCourierSelector>();
        services.AddScoped<AssignmentService>();

        services.AddScoped<IIntegrationEventHandler<OrderReadyForPickupIntegrationEvent>,
            OrderReadyForPickupIntegrationEventHandler>();
        services.AddScoped<IIntegrationEventHandler<OrderCancelledIntegrationEvent>,
            OrderCancelledIntegrationEventHandler>();

        return services;
    }
}
