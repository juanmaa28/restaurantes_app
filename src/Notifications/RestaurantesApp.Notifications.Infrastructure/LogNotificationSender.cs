using Microsoft.Extensions.Logging;
using RestaurantesApp.Notifications.Application.Abstractions;
using RestaurantesApp.Notifications.Domain;

namespace RestaurantesApp.Notifications.Infrastructure;

public sealed class LogNotificationSender(ILogger<LogNotificationSender> logger) : INotificationSender
{
    public Task SendAsync(NotificationRecord notification, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[NOTIFICATION] {Channel} -> {Recipient} | {Subject}: {Body}",
            notification.Channel, notification.Recipient, notification.Subject, notification.Body);
        return Task.CompletedTask;
    }
}
