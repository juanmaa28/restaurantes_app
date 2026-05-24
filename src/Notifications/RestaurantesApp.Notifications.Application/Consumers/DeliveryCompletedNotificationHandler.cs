using Microsoft.Extensions.Logging;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.IntegrationEvents;
using RestaurantesApp.Notifications.Application.Abstractions;
using RestaurantesApp.Notifications.Domain;

namespace RestaurantesApp.Notifications.Application.Consumers;

public sealed class DeliveryCompletedNotificationHandler(
    INotificationSender sender,
    INotificationLog log,
    ILogger<DeliveryCompletedNotificationHandler> logger)
    : IIntegrationEventHandler<DeliveryCompletedIntegrationEvent>
{
    public async Task HandleAsync(DeliveryCompletedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        var record = new NotificationRecord(
            Guid.NewGuid(),
            Channel: "email",
            Recipient: $"order:{integrationEvent.OrderId}",
            Subject: "Order delivered",
            Body: $"Order {integrationEvent.OrderId} has been delivered.",
            SentAt: DateTimeOffset.UtcNow);

        await sender.SendAsync(record, cancellationToken);
        await log.AppendAsync(record, cancellationToken);
        logger.LogInformation("Notification sent for DeliveryCompleted {OrderId}", integrationEvent.OrderId);
    }
}
