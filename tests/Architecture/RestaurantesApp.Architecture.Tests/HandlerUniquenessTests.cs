using System.Reflection;
using FluentAssertions;
using MediatR;
using Xunit;

namespace RestaurantesApp.Architecture.Tests;

public class HandlerUniquenessTests
{
    private static readonly Assembly[] ApplicationAssemblies =
    [
        typeof(RestaurantesApp.Catalog.Application.Commands.CreateRestaurantCommand).Assembly,
        typeof(RestaurantesApp.Ordering.Application.Commands.PlaceOrderCommand).Assembly,
        typeof(RestaurantesApp.Payments.Application.Commands.CreatePaymentCommand).Assembly,
        typeof(RestaurantesApp.Delivery.Application.Couriers.Commands.RegisterCourierCommand).Assembly,
        typeof(RestaurantesApp.Identity.Application.Users.Commands.RegisterCustomerCommand).Assembly,
    ];

    [Fact]
    public void EachRequestType_HasExactlyOneHandler_WithinItsContext()
    {
        var violations = new List<string>();
        var requestHandlerType = typeof(IRequestHandler<,>);

        foreach (var assembly in ApplicationAssemblies)
        {
            var handlersByRequest = assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract)
                .SelectMany(t => t.GetInterfaces()
                    .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == requestHandlerType)
                    .Select(i => new { Handler = t, ClosedInterface = i }))
                .GroupBy(x => x.ClosedInterface.ToString())
                .Where(g => g.Count() > 1);

            foreach (var group in handlersByRequest)
            {
                var names = string.Join(", ", group.Select(x => x.Handler.Name));
                violations.Add($"{assembly.GetName().Name}: multiple handlers for {group.Key}: [{names}]");
            }
        }

        violations.Should().BeEmpty(
            because: "each IRequest type must have exactly one IRequestHandler implementation within its context assembly");
    }
}
