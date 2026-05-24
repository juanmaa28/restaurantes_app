using System.Text.RegularExpressions;
using RestaurantesApp.BuildingBlocks.Domain;

namespace RestaurantesApp.Identity.Domain.ValueObjects;

public sealed class EmailAddress : ValueObject
{
    public string Value { get; }

    private EmailAddress(string value) => Value = value;

    public static EmailAddress From(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email address cannot be empty.", nameof(email));

        var normalized = email.Trim().ToLowerInvariant();

        if (!Regex.IsMatch(normalized, @"^[^@\s]+@[^@\s]+$"))
            throw new ArgumentException($"'{email}' is not a valid email address.", nameof(email));

        return new EmailAddress(normalized);
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
