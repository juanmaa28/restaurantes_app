using Microsoft.Extensions.DependencyInjection;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.IntegrationEvents;
using RestaurantesApp.Ordering.Application.IntegrationEvents;
using RestaurantesApp.Payments.Application.Abstractions;
using RestaurantesApp.Payments.Application.IntegrationEventHandlers;
using RestaurantesApp.Payments.Infrastructure.Authorizer;
using RestaurantesApp.Payments.Infrastructure.IntegrationEventHandlers;
using RestaurantesApp.Payments.Infrastructure.Persistence;

namespace RestaurantesApp.Payments.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentsInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<InMemoryPaymentRepository>();
        services.AddSingleton<IPaymentRepository>(sp => sp.GetRequiredService<InMemoryPaymentRepository>());

        services.AddSingleton<AuthorizerConfig>();
        services.AddSingleton<IPaymentAuthorizerConfigurator>(sp => sp.GetRequiredService<AuthorizerConfig>());
        services.AddScoped<IExternalPaymentAuthorizer, InMemoryPaymentAuthorizer>();

        services.AddScoped<IIntegrationEventHandler<OrderPlacedIntegrationEvent>,
            OrderPlacedIntegrationEventHandler>();
        services.AddScoped<IIntegrationEventHandler<DeliveryCompletedIntegrationEvent>,
            DeliveryCompletedIntegrationEventHandler>();

        return services;
    }
}
