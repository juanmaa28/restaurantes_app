using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Identity.Application.Abstractions;
using RestaurantesApp.Identity.Domain.ValueObjects;

namespace RestaurantesApp.Identity.Application.Authentication.Commands;

public sealed record LoginCommand(string Email, string Password) : IRequest<Result<LoginResult>>;
public sealed record LoginResult(string Token, Guid UserId, IReadOnlyList<string> Roles);

public sealed class LoginCommandHandler(
    IUserRepository repository,
    IPasswordHasher hasher,
    ITokenStore tokenStore) : IRequestHandler<LoginCommand, Result<LoginResult>>
{
    public async Task<Result<LoginResult>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        EmailAddress email;
        try { email = EmailAddress.From(request.Email); }
        catch { return Result<LoginResult>.Failure("Invalid credentials.", "invalid-credentials"); }

        var user = await repository.FindByEmailAsync(email, cancellationToken);
        if (user is null || !hasher.Verify(request.Password, user.PasswordHash))
            return Result<LoginResult>.Failure("Invalid credentials.", "invalid-credentials");

        if (!user.IsActive)
            return Result<LoginResult>.Failure("Account is deactivated.", "account-deactivated");

        var token = await tokenStore.IssueAsync(user.Id.Value, cancellationToken);
        return Result<LoginResult>.Success(new LoginResult(token, user.Id.Value, user.Roles));
    }
}
