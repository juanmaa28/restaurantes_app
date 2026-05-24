using FluentAssertions;
using RestaurantesApp.Identity.Infrastructure.Crypto;
using Xunit;

namespace RestaurantesApp.Identity.Infrastructure.Tests;

public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_ProducesNonEmptyStoredValue()
    {
        var hash = _hasher.Hash("secret123");
        hash.Value.Should().StartWith("pbkdf2-sha256:");
    }

    [Fact]
    public void Verify_CorrectPassword_ReturnsTrue()
    {
        var hash = _hasher.Hash("mypassword");
        _hasher.Verify("mypassword", hash).Should().BeTrue();
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var hash = _hasher.Hash("mypassword");
        _hasher.Verify("wrongpassword", hash).Should().BeFalse();
    }

    [Fact]
    public void Hash_SamePlaintext_ProducesDifferentHashes()
    {
        var hash1 = _hasher.Hash("samepassword");
        var hash2 = _hasher.Hash("samepassword");
        hash1.Value.Should().NotBe(hash2.Value, because: "each hash uses a random salt");
    }

    [Fact]
    public void Verify_TamperedHash_ReturnsFalse()
    {
        var hash = _hasher.Hash("password");
        var tampered = RestaurantesApp.Identity.Domain.ValueObjects.PasswordHash.Restore("pbkdf2-sha256:100000:invalidsalt==:invalidhash==");
        _hasher.Verify("password", tampered).Should().BeFalse();
    }
}
