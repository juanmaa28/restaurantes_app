namespace RestaurantesApp.Identity.Application.Abstractions;

public interface ITokenStore
{
    Task<string> IssueAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Guid?> ResolveAsync(string token, CancellationToken cancellationToken = default);
    Task RevokeAsync(string token, CancellationToken cancellationToken = default);
}
