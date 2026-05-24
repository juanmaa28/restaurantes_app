using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.BuildingBlocks.Infrastructure.Messaging;

public static class RabbitMqServiceCollectionExtensions
{
    public static IServiceCollection AddRabbitMqEventBus(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));
        services.AddSingleton<RabbitMqConnection>();
        services.AddSingleton<IIntegrationEventBus, RabbitMqIntegrationEventBus>();
        services.AddHostedService<RabbitMqEventSubscriber>();
        return services;
    }

    public static IServiceCollection SubscribeToIntegrationEvent<TEvent>(this IServiceCollection services)
        where TEvent : IIntegrationEvent
    {
        services.AddSingleton(new EventSubscription(typeof(TEvent)));
        return services;
    }
}
