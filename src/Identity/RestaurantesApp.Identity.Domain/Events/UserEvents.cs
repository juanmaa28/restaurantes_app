using RestaurantesApp.BuildingBlocks.Domain;
using RestaurantesApp.Identity.Domain.ValueObjects;

namespace RestaurantesApp.Identity.Domain.Events;

public sealed record UserCreatedDomainEvent(UserId UserId, string Email, IReadOnlyList<string> Roles) : IDomainEvent;
public sealed record UserDeactivatedDomainEvent(UserId UserId) : IDomainEvent;
public sealed record UserActivatedDomainEvent(UserId UserId) : IDomainEvent;
public sealed record UserRolesChangedDomainEvent(UserId UserId, IReadOnlyList<string> NewRoles) : IDomainEvent;
public sealed record UserPasswordChangedDomainEvent(UserId UserId) : IDomainEvent;
