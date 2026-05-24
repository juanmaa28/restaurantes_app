namespace RestaurantesApp.Identity.Domain.ValueObjects;

public sealed class PasswordHash
{
    public string Value { get; }

    private PasswordHash(string value) => Value = value;

    public static PasswordHash Restore(string stored) => new(stored);

    internal static PasswordHash FromHasher(string computed) => new(computed);

    public override string ToString() => "[REDACTED]";
}
