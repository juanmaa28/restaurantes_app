using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Identity.Domain.Events;
using RestaurantesApp.Identity.Domain.ValueObjects;

namespace RestaurantesApp.Identity.Domain.Aggregates;

public sealed class User : AggregateRoot<UserId>
{
    private readonly List<string> _roles = [];

    public EmailAddress Email { get; private set; }
    public PasswordHash PasswordHash { get; private set; }
    public bool IsActive { get; private set; }
    public Guid? RestaurantId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyList<string> Roles => _roles.AsReadOnly();

    private User() { Email = null!; PasswordHash = null!; }

    public static Result<User> Create(
        UserId id, EmailAddress email, PasswordHash hash,
        IReadOnlyList<string> roles, Guid? restaurantId, DateTimeOffset now)
    {
        var validationError = ValidateRoles(roles, restaurantId);
        if (validationError is not null)
            return Result<User>.Failure(validationError, "invalid-roles");

        var user = new User
        {
            Id = id,
            Email = email,
            PasswordHash = hash,
            IsActive = true,
            RestaurantId = restaurantId,
            CreatedAt = now
        };
        user._roles.AddRange(roles);
        user.RaiseDomainEvent(new UserCreatedDomainEvent(id, email.Value, roles));
        return Result<User>.Success(user);
    }

    public Result Deactivate()
    {
        if (!IsActive) return Result.Failure("User is already deactivated.", "already-deactivated");
        IsActive = false;
        RaiseDomainEvent(new UserDeactivatedDomainEvent(Id));
        return Result.Success();
    }

    public Result Activate()
    {
        if (IsActive) return Result.Failure("User is already active.", "already-active");
        IsActive = true;
        RaiseDomainEvent(new UserActivatedDomainEvent(Id));
        return Result.Success();
    }

    public Result ChangeRoles(IReadOnlyList<string> newRoles, Guid? restaurantId)
    {
        var validationError = ValidateRoles(newRoles, restaurantId);
        if (validationError is not null)
            return Result.Failure(validationError, "invalid-roles");

        _roles.Clear();
        _roles.AddRange(newRoles);
        RestaurantId = restaurantId;
        RaiseDomainEvent(new UserRolesChangedDomainEvent(Id, newRoles));
        return Result.Success();
    }

    public Result ChangePassword(PasswordHash newHash)
    {
        PasswordHash = newHash;
        RaiseDomainEvent(new UserPasswordChangedDomainEvent(Id));
        return Result.Success();
    }

    private static string? ValidateRoles(IReadOnlyList<string> roles, Guid? restaurantId)
    {
        if (roles.Count == 0)
            return "User must have at least one role.";

        foreach (var role in roles)
        {
            if (!RoleName.IsValid(role))
                return $"'{role}' is not a valid role.";
        }

        var needsRestaurant = roles.Any(r =>
            r is RoleName.RestaurantManager or RoleName.RestaurantStaff);

        if (needsRestaurant && restaurantId is null)
            return "RestaurantManager and RestaurantStaff roles require a RestaurantId.";

        if (roles.Contains(RoleName.Courier) && restaurantId is not null)
            return "Courier role must not have a RestaurantId.";

        return null;
    }
}
