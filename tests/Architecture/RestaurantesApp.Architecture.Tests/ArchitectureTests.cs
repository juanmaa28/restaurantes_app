using System.Reflection;
using FluentAssertions;
using Xunit;

namespace RestaurantesApp.Architecture.Tests;

public class ArchitectureTests
{
    private static readonly Assembly[] DomainAssemblies =
    [
        typeof(RestaurantesApp.Catalog.Domain.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Ordering.Domain.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Payments.Domain.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Delivery.Domain.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Identity.Domain.AssemblyMarker).Assembly,
    ];

    private static readonly Assembly[] InfrastructureAssemblies =
    [
        typeof(RestaurantesApp.Catalog.Infrastructure.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Ordering.Infrastructure.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Payments.Infrastructure.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Delivery.Infrastructure.AssemblyMarker).Assembly,
        typeof(RestaurantesApp.Identity.Infrastructure.AssemblyMarker).Assembly,
    ];

    [Fact]
    public void DomainAssemblies_ShouldNotReferenceInfrastructureAssemblies()
    {
        var infrastructureAssemblyNames = InfrastructureAssemblies
            .Select(a => a.GetName().Name!)
            .ToHashSet();

        foreach (var domainAssembly in DomainAssemblies)
        {
            var referenced = domainAssembly.GetReferencedAssemblies()
                .Select(a => a.Name!)
                .Where(name => infrastructureAssemblyNames.Contains(name))
                .ToList();

            referenced.Should().BeEmpty(
                because: $"{domainAssembly.GetName().Name} must not reference infrastructure assemblies");
        }
    }

    [Fact]
    public void DomainAssemblies_ShouldNotReferenceAspNetCore()
    {
        foreach (var domainAssembly in DomainAssemblies)
        {
            var aspNetRefs = domainAssembly.GetReferencedAssemblies()
                .Where(a => a.Name!.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal))
                .ToList();

            aspNetRefs.Should().BeEmpty(
                because: $"{domainAssembly.GetName().Name} must not reference ASP.NET Core");
        }
    }

    [Fact]
    public void DomainTypes_ShouldNotHaveForbiddenSuffixes()
    {
        var forbidden = new[] { "Manager", "Helper", "Utils", "Utility", "Common" };

        foreach (var assembly in DomainAssemblies)
        {
            var violations = assembly.GetTypes()
                .Where(t => forbidden.Any(suffix => t.Name.EndsWith(suffix, StringComparison.Ordinal)))
                .Select(t => t.FullName!)
                .ToList();

            violations.Should().BeEmpty(
                because: "Domain types must not use god-class naming suffixes");
        }
    }
}
