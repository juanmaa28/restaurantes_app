using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Identity.Application.Abstractions;
using RestaurantesApp.Identity.Domain.ValueObjects;

namespace RestaurantesApp.Identity.Application.Users.Commands;

public sealed record DeactivateUserCommand(Guid UserId) : IRequest<Result>;

public sealed class DeactivateUserCommandHandler(IUserRepository repository)
    : IRequestHandler<DeactivateUserCommand, Result>
{
    public async Task<Result> Handle(DeactivateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(UserId.From(request.UserId), cancellationToken);
        var result = user.Deactivate();
        if (result.IsSuccess) await repository.UpdateAsync(user, cancellationToken);
        return result;
    }
}
