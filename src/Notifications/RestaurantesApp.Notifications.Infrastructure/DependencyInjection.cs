using Microsoft.Extensions.DependencyInjection;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.IntegrationEvents;
using RestaurantesApp.Notifications.Application.Abstractions;
using RestaurantesApp.Notifications.Application.Consumers;
using RestaurantesApp.Ordering.Application.IntegrationEvents;
using RestaurantesApp.Payments.Application.IntegrationEvents;

namespace RestaurantesApp.Notifications.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationsInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<InMemoryNotificationLog>();
        services.AddSingleton<INotificationLog>(sp => sp.GetRequiredService<InMemoryNotificationLog>());
        services.AddSingleton<INotificationSender, LogNotificationSender>();

        services.AddScoped<IIntegrationEventHandler<OrderPlacedIntegrationEvent>, OrderPlacedNotificationHandler>();
        services.AddScoped<IIntegrationEventHandler<PaymentApprovedIntegrationEvent>, PaymentApprovedNotificationHandler>();
        services.AddScoped<IIntegrationEventHandler<DeliveryCompletedIntegrationEvent>, DeliveryCompletedNotificationHandler>();

        return services;
    }
}
