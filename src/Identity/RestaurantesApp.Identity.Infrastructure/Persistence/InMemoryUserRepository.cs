using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.Identity.Application.Abstractions;
using RestaurantesApp.Identity.Domain.Aggregates;
using RestaurantesApp.Identity.Domain.ValueObjects;

namespace RestaurantesApp.Identity.Infrastructure.Persistence;

public sealed class InMemoryUserRepository
    : InMemoryRepository<User, UserId>, IUserRepository
{
    public Task<User?> FindByIdAsync(UserId id, CancellationToken cancellationToken = default)
    {
        Store.TryGetValue(id, out var entry);
        return Task.FromResult<User?>(entry.Aggregate);
    }

    public Task<User> GetByIdAsync(UserId id, CancellationToken cancellationToken = default)
    {
        if (!Store.TryGetValue(id, out var entry))
            throw NotFound(id);
        return Task.FromResult(entry.Aggregate);
    }

    public Task<User?> FindByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default)
    {
        var user = Store.Values.Select(e => e.Aggregate)
            .FirstOrDefault(u => u.Email.Value == email.Value);
        return Task.FromResult<User?>(user);
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        if (!Store.TryAdd(user.Id, (user, 0)))
            throw new InvalidOperationException($"User {user.Id} already exists.");
        return Task.CompletedTask;
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        if (!Store.TryGetValue(user.Id, out var current))
            throw NotFound(user.Id);
        Store.TryUpdate(user.Id, (user, current.Version + 1), current);
        return Task.CompletedTask;
    }
}
