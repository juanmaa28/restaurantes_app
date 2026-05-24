using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Identity.Application.Abstractions;

namespace RestaurantesApp.Identity.Application.Authentication.Commands;

public sealed record LogoutCommand(string Token) : IRequest<Result>;

public sealed class LogoutCommandHandler(ITokenStore tokenStore)
    : IRequestHandler<LogoutCommand, Result>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        await tokenStore.RevokeAsync(request.Token, cancellationToken);
        return Result.Success();
    }
}
