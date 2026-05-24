using System.Collections.Concurrent;
using System.Security.Cryptography;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Identity.Application.Abstractions;

namespace RestaurantesApp.Identity.Infrastructure.Tokens;

public sealed class InMemoryTokenStore(IClock clock) : ITokenStore
{
    private static readonly TimeSpan TokenTtl = TimeSpan.FromHours(8);
    private readonly ConcurrentDictionary<string, (Guid UserId, DateTimeOffset ExpiresAt)> _tokens = new();

    public Task<string> IssueAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var bytes = RandomNumberGenerator.GetBytes(16);
        var token = Convert.ToBase64String(bytes)
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

        _tokens[token] = (userId, clock.UtcNow.Add(TokenTtl));
        return Task.FromResult(token);
    }

    public Task<Guid?> ResolveAsync(string token, CancellationToken cancellationToken = default)
    {
        if (!_tokens.TryGetValue(token, out var entry))
            return Task.FromResult<Guid?>(null);

        if (entry.ExpiresAt < clock.UtcNow)
        {
            _tokens.TryRemove(token, out _);
            return Task.FromResult<Guid?>(null);
        }

        return Task.FromResult<Guid?>(entry.UserId);
    }

    public Task RevokeAsync(string token, CancellationToken cancellationToken = default)
    {
        _tokens.TryRemove(token, out _);
        return Task.CompletedTask;
    }

    public void Reset() => _tokens.Clear();
}
