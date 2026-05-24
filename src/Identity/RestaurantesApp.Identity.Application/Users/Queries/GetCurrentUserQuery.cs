using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Identity.Application.Abstractions;
using RestaurantesApp.Identity.Domain.ValueObjects;

namespace RestaurantesApp.Identity.Application.Users.Queries;

public sealed record GetCurrentUserQuery : IRequest<UserDto?>;

public sealed record UserDto(
    Guid Id, string Email, IReadOnlyList<string> Roles,
    Guid? RestaurantId, bool IsActive, DateTimeOffset CreatedAt);

public sealed class GetCurrentUserQueryHandler(
    IUserRepository repository, ICurrentUserService currentUser)
    : IRequestHandler<GetCurrentUserQuery, UserDto?>
{
    public async Task<UserDto?> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated) return null;
        var user = await repository.FindByIdAsync(UserId.From(currentUser.UserId), cancellationToken);
        return user is null ? null : MapUser(user);
    }

    internal static UserDto MapUser(Domain.Aggregates.User u) =>
        new(u.Id.Value, u.Email.Value, u.Roles, u.RestaurantId, u.IsActive, u.CreatedAt);
}
