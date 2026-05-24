using MediatR;
using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.Ordering.Application.Commands;

public sealed record ConfirmOrderCommand(Guid OrderId) : IRequest<Result>;
