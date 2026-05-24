namespace RestaurantesApp.Notifications.Domain;

public sealed record NotificationRecord(
    Guid Id,
    string Channel,
    string Recipient,
    string Subject,
    string Body,
    DateTimeOffset SentAt);
