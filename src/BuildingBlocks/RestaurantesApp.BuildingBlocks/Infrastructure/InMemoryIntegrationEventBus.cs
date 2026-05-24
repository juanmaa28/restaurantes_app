using Microsoft.Extensions.DependencyInjection;
using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.BuildingBlocks.Infrastructure;

public sealed class InMemoryIntegrationEventBus(IServiceScopeFactory scopeFactory) : IIntegrationEventBus
{
    public async Task PublishAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var sp = scope.ServiceProvider;

        var handlerType = typeof(IIntegrationEventHandler<>).MakeGenericType(integrationEvent.GetType());
        var enumerableType = typeof(IEnumerable<>).MakeGenericType(handlerType);
        var handlers = (IEnumerable<object>)sp.GetService(enumerableType)!;

        foreach (var handler in handlers)
        {
            var method = handlerType.GetMethod("HandleAsync")!;
            await (Task)method.Invoke(handler, [integrationEvent, cancellationToken])!;
        }
    }
}
