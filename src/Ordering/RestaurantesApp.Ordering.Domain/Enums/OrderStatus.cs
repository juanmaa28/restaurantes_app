namespace RestaurantesApp.Ordering.Domain.Enums;

public enum OrderStatus
{
    Pending,
    Confirmed,
    Preparing,
    Ready,
    OutForDelivery,
    Delivered,
    Cancelled
}
