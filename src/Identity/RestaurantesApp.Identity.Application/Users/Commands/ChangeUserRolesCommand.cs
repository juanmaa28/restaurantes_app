using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Identity.Application.Abstractions;
using RestaurantesApp.Identity.Domain.ValueObjects;

namespace RestaurantesApp.Identity.Application.Users.Commands;

public sealed record ChangeUserRolesCommand(
    Guid UserId, IReadOnlyList<string> Roles, Guid? RestaurantId)
    : IRequest<Result>;

public sealed class ChangeUserRolesCommandHandler(IUserRepository repository)
    : IRequestHandler<ChangeUserRolesCommand, Result>
{
    public async Task<Result> Handle(ChangeUserRolesCommand request, CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(UserId.From(request.UserId), cancellationToken);
        var result = user.ChangeRoles(request.Roles, request.RestaurantId);
        if (result.IsSuccess) await repository.UpdateAsync(user, cancellationToken);
        return result;
    }
}
