using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Identity.Application.Abstractions;
using RestaurantesApp.Identity.Domain.Aggregates;
using RestaurantesApp.Identity.Domain.ValueObjects;

namespace RestaurantesApp.Identity.Application.Users.Commands;

public sealed record CreateUserCommand(
    string Email, string Password, IReadOnlyList<string> Roles, Guid? RestaurantId)
    : IRequest<Result<Guid>>;

public sealed class CreateUserCommandHandler(
    IUserRepository repository,
    IPasswordHasher hasher,
    IIdGenerator idGenerator,
    IClock clock) : IRequestHandler<CreateUserCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        EmailAddress email;
        try { email = EmailAddress.From(request.Email); }
        catch (ArgumentException ex) { return Result<Guid>.Failure(ex.Message, "invalid-email"); }

        var existing = await repository.FindByEmailAsync(email, cancellationToken);
        if (existing is not null)
            return Result<Guid>.Failure("Email address is already registered.", "duplicate-email");

        var hash = hasher.Hash(request.Password);
        var userId = UserId.From(idGenerator.NewId());
        var result = User.Create(userId, email, hash, request.Roles, request.RestaurantId, clock.UtcNow);
        if (!result.IsSuccess) return result.Map(_ => Guid.Empty);

        await repository.AddAsync(result.Value!, cancellationToken);
        return Result<Guid>.Success(userId.Value);
    }
}
