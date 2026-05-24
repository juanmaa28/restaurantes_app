using FluentAssertions;
using NSubstitute;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Identity.Infrastructure.Tokens;
using Xunit;

namespace RestaurantesApp.Identity.Infrastructure.Tests;

public class InMemoryTokenStoreTests
{
    private readonly IClock _clock = Substitute.For<IClock>();
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    public InMemoryTokenStoreTests()
    {
        _clock.UtcNow.Returns(Now);
    }

    [Fact]
    public async Task IssueAsync_ReturnsNonEmptyToken()
    {
        var store = new InMemoryTokenStore(_clock);
        var token = await store.IssueAsync(Guid.NewGuid());
        token.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task IssueAsync_ThenResolve_ReturnsUserId()
    {
        var store = new InMemoryTokenStore(_clock);
        var userId = Guid.NewGuid();
        var token = await store.IssueAsync(userId);

        var resolved = await store.ResolveAsync(token);

        resolved.Should().Be(userId);
    }

    [Fact]
    public async Task ResolveAsync_UnknownToken_ReturnsNull()
    {
        var store = new InMemoryTokenStore(_clock);

        var result = await store.ResolveAsync("not-a-real-token");

        result.Should().BeNull();
    }

    [Fact]
    public async Task RevokeAsync_TokenNoLongerResolves()
    {
        var store = new InMemoryTokenStore(_clock);
        var userId = Guid.NewGuid();
        var token = await store.IssueAsync(userId);

        await store.RevokeAsync(token);
        var result = await store.ResolveAsync(token);

        result.Should().BeNull();
    }

    [Fact]
    public async Task ResolveAsync_ExpiredToken_ReturnsNull()
    {
        _clock.UtcNow.Returns(Now);
        var store = new InMemoryTokenStore(_clock);
        var userId = Guid.NewGuid();
        var token = await store.IssueAsync(userId);

        // Advance clock past 8-hour TTL
        _clock.UtcNow.Returns(Now.AddHours(9));
        var result = await store.ResolveAsync(token);

        result.Should().BeNull();
    }

    [Fact]
    public async Task IssueAsync_TwoTokens_AreDifferent()
    {
        var store = new InMemoryTokenStore(_clock);
        var t1 = await store.IssueAsync(Guid.NewGuid());
        var t2 = await store.IssueAsync(Guid.NewGuid());
        t1.Should().NotBe(t2);
    }
}
