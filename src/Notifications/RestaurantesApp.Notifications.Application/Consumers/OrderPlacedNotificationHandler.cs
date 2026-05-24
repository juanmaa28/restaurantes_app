using Microsoft.Extensions.Logging;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Notifications.Application.Abstractions;
using RestaurantesApp.Notifications.Domain;
using RestaurantesApp.Ordering.Application.IntegrationEvents;

namespace RestaurantesApp.Notifications.Application.Consumers;

public sealed class OrderPlacedNotificationHandler(
    INotificationSender sender,
    INotificationLog log,
    ILogger<OrderPlacedNotificationHandler> logger)
    : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
{
    public async Task HandleAsync(OrderPlacedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        var record = new NotificationRecord(
            Guid.NewGuid(),
            Channel: "email",
            Recipient: $"customer:{integrationEvent.CustomerId}",
            Subject: "Order received",
            Body: $"Your order {integrationEvent.OrderId} has been received.",
            SentAt: DateTimeOffset.UtcNow);

        await sender.SendAsync(record, cancellationToken);
        await log.AppendAsync(record, cancellationToken);
        logger.LogInformation("Notification sent for OrderPlaced {OrderId}", integrationEvent.OrderId);
    }
}
