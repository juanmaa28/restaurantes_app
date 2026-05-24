using FluentAssertions;
using RestaurantesApp.Identity.Domain.Aggregates;
using RestaurantesApp.Identity.Domain.ValueObjects;
using Xunit;

namespace RestaurantesApp.Identity.Domain.Tests;

public class UserTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private static User CreateCustomer(string email = "alice@example.com")
    {
        var id = UserId.From(Guid.NewGuid());
        var emailAddr = EmailAddress.From(email);
        var hash = PasswordHash.Restore("pbkdf2-sha256:100000:abc:def");
        var result = User.Create(id, emailAddr, hash, [RoleName.Customer], null, Now);
        return result.Value!;
    }

    [Fact]
    public void Create_Customer_Succeeds()
    {
        var user = CreateCustomer();
        user.Roles.Should().Contain(RoleName.Customer);
        user.IsActive.Should().BeTrue();
        user.RestaurantId.Should().BeNull();
    }

    [Fact]
    public void Create_ManagerWithRestaurantId_Succeeds()
    {
        var restaurantId = Guid.NewGuid();
        var result = User.Create(
            UserId.From(Guid.NewGuid()),
            EmailAddress.From("mgr@example.com"),
            PasswordHash.Restore("hash"),
            [RoleName.RestaurantManager], restaurantId, Now);

        result.IsSuccess.Should().BeTrue();
        result.Value!.RestaurantId.Should().Be(restaurantId);
    }

    [Fact]
    public void Create_ManagerWithoutRestaurantId_Fails()
    {
        var result = User.Create(
            UserId.From(Guid.NewGuid()),
            EmailAddress.From("mgr@example.com"),
            PasswordHash.Restore("hash"),
            [RoleName.RestaurantManager], null, Now);

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void Create_CourierWithRestaurantId_Fails()
    {
        var result = User.Create(
            UserId.From(Guid.NewGuid()),
            EmailAddress.From("courier@example.com"),
            PasswordHash.Restore("hash"),
            [RoleName.Courier], Guid.NewGuid(), Now);

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void Create_NoRoles_Fails()
    {
        var result = User.Create(
            UserId.From(Guid.NewGuid()),
            EmailAddress.From("empty@example.com"),
            PasswordHash.Restore("hash"),
            [], null, Now);

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void Deactivate_ActiveUser_Succeeds()
    {
        var user = CreateCustomer();
        var result = user.Deactivate();
        result.IsSuccess.Should().BeTrue();
        user.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Deactivate_AlreadyInactive_Fails()
    {
        var user = CreateCustomer();
        user.Deactivate();
        var result = user.Deactivate();
        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public void EmailAddress_NormalizesToLowercase()
    {
        var email = EmailAddress.From("ALICE@Example.COM");
        email.Value.Should().Be("alice@example.com");
    }

    [Fact]
    public void EmailAddress_InvalidFormat_Throws()
    {
        var act = () => EmailAddress.From("not-an-email");
        act.Should().Throw<ArgumentException>();
    }
}
