using System.Collections.Concurrent;
using RestaurantesApp.Notifications.Application.Abstractions;
using RestaurantesApp.Notifications.Domain;

namespace RestaurantesApp.Notifications.Infrastructure;

public sealed class InMemoryNotificationLog : INotificationLog
{
    private readonly ConcurrentQueue<NotificationRecord> _records = new();
    private const int MaxSize = 500;

    public Task AppendAsync(NotificationRecord notification, CancellationToken cancellationToken = default)
    {
        _records.Enqueue(notification);
        while (_records.Count > MaxSize && _records.TryDequeue(out _)) { }
        return Task.CompletedTask;
    }

    public IReadOnlyList<NotificationRecord> Recent(int count = 50)
        => _records.Reverse().Take(count).ToList();
}
