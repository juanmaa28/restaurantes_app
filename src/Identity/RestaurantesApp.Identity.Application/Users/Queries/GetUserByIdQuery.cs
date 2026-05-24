using MediatR;
using RestaurantesApp.Identity.Application.Abstractions;
using RestaurantesApp.Identity.Domain.ValueObjects;

namespace RestaurantesApp.Identity.Application.Users.Queries;

public sealed record GetUserByIdQuery(Guid UserId) : IRequest<UserDto?>;

public sealed class GetUserByIdQueryHandler(IUserRepository repository)
    : IRequestHandler<GetUserByIdQuery, UserDto?>
{
    public async Task<UserDto?> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var user = await repository.FindByIdAsync(UserId.From(request.UserId), cancellationToken);
        return user is null ? null : GetCurrentUserQueryHandler.MapUser(user);
    }
}
