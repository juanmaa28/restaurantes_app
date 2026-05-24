using System.Reflection;
using FluentAssertions;
using Xunit;

namespace RestaurantesApp.Architecture.Tests;

public class NamingTaboosTests
{
    private static readonly Assembly[] AllProductionAssemblies =
    [
        typeof(RestaurantesApp.BuildingBlocks.Application.IUnitOfWork).Assembly,
        typeof(RestaurantesApp.Catalog.Domain.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Catalog.Application.Commands.CreateRestaurantCommand).Assembly,
        typeof(RestaurantesApp.Catalog.Infrastructure.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Ordering.Domain.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Ordering.Application.Commands.PlaceOrderCommand).Assembly,
        typeof(RestaurantesApp.Ordering.Infrastructure.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Payments.Domain.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Payments.Application.Commands.CreatePaymentCommand).Assembly,
        typeof(RestaurantesApp.Payments.Infrastructure.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Delivery.Domain.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Delivery.Application.Couriers.Commands.RegisterCourierCommand).Assembly,
        typeof(RestaurantesApp.Delivery.Infrastructure.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Identity.Domain.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Identity.Application.Users.Commands.RegisterCustomerCommand).Assembly,
        typeof(RestaurantesApp.Identity.Infrastructure.AssemblyMarker).Assembly,
    ];

    private static readonly string[] ForbiddenSuffixes =
        ["Manager", "Helper", "Utils", "Utility", "Common", "Shared"];

    [Fact]
    public void AllProductionTypes_ShouldNotHaveForbiddenSuffixes()
    {
        var violations = new List<string>();

        foreach (var assembly in AllProductionAssemblies)
        {
            var offending = assembly.GetTypes()
                .Where(t => t.IsClass || t.IsInterface)
                .Where(t => ForbiddenSuffixes.Any(s => t.Name.EndsWith(s, StringComparison.Ordinal)))
                .Select(t => $"{assembly.GetName().Name}: {t.FullName}");

            violations.AddRange(offending);
        }

        violations.Should().BeEmpty(
            because: "no type in any production assembly may use god-class naming suffixes: Manager, Helper, Utils, Utility, Common, Shared");
    }
}
