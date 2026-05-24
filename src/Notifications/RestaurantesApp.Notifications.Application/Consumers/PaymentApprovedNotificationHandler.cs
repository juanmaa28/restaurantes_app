using Microsoft.Extensions.Logging;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Notifications.Application.Abstractions;
using RestaurantesApp.Notifications.Domain;
using RestaurantesApp.Payments.Application.IntegrationEvents;

namespace RestaurantesApp.Notifications.Application.Consumers;

public sealed class PaymentApprovedNotificationHandler(
    INotificationSender sender,
    INotificationLog log,
    ILogger<PaymentApprovedNotificationHandler> logger)
    : IIntegrationEventHandler<PaymentApprovedIntegrationEvent>
{
    public async Task HandleAsync(PaymentApprovedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        var record = new NotificationRecord(
            Guid.NewGuid(),
            Channel: "email",
            Recipient: $"order:{integrationEvent.OrderId}",
            Subject: "Payment approved",
            Body: $"Payment for order {integrationEvent.OrderId} was approved.",
            SentAt: DateTimeOffset.UtcNow);

        await sender.SendAsync(record, cancellationToken);
        await log.AppendAsync(record, cancellationToken);
        logger.LogInformation("Notification sent for PaymentApproved {OrderId}", integrationEvent.OrderId);
    }
}
