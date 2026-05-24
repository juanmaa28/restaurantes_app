using RestaurantesApp.Notifications.Domain;

namespace RestaurantesApp.Notifications.Application.Abstractions;

public interface INotificationSender
{
    Task SendAsync(NotificationRecord notification, CancellationToken cancellationToken = default);
}

public interface INotificationLog
{
    Task AppendAsync(NotificationRecord notification, CancellationToken cancellationToken = default);
    IReadOnlyList<NotificationRecord> Recent(int count = 50);
}
