using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Delivery.Application.Abstractions;
using RestaurantesApp.Delivery.Domain.Aggregates;
using RestaurantesApp.Delivery.Domain.ValueObjects;

namespace RestaurantesApp.Delivery.Application.Couriers.Commands;

public sealed record RegisterCourierCommand(string Name, string Phone) : IRequest<Result<Guid>>;

public sealed class RegisterCourierCommandHandler(
    ICourierRepository repository,
    IIdGenerator idGenerator,
    IClock clock) : IRequestHandler<RegisterCourierCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(RegisterCourierCommand request, CancellationToken cancellationToken)
    {
        var courierId = CourierId.From(idGenerator.NewId());
        var courier = Courier.Register(courierId, request.Name, request.Phone, clock.UtcNow);
        await repository.AddAsync(courier, cancellationToken);
        return Result<Guid>.Success(courierId.Value);
    }
}
