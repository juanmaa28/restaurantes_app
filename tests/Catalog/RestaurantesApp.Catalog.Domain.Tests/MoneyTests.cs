using FluentAssertions;
using RestaurantesApp.Catalog.Domain.ValueObjects;
using Xunit;

namespace RestaurantesApp.Catalog.Domain.Tests;

public class MoneyTests
{
    [Fact]
    public void Of_WithPositiveAmount_Succeeds()
    {
        var money = Money.Of(5.00m, "USD");
        money.Amount.Should().Be(5.00m);
        money.Currency.Should().Be("USD");
    }

    [Fact]
    public void Of_WithZeroAmount_Succeeds()
    {
        var money = Money.Of(0m, "USD");
        money.Amount.Should().Be(0m);
    }

    [Fact]
    public void Of_WithNegativeAmount_Throws()
    {
        var act = () => Money.Of(-1m, "USD");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Of_NormalizesCurrencyToUpperCase()
    {
        var money = Money.Of(1m, "usd");
        money.Currency.Should().Be("USD");
    }

    [Fact]
    public void Of_WithEmptyCurrency_Throws()
    {
        var act = () => Money.Of(1m, "");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Equality_SameAmountAndCurrency_AreEqual()
    {
        var a = Money.Of(3.50m, "USD");
        var b = Money.Of(3.50m, "USD");
        a.Should().Be(b);
    }

    [Fact]
    public void Equality_DifferentAmount_NotEqual()
    {
        var a = Money.Of(3.50m, "USD");
        var b = Money.Of(4.00m, "USD");
        a.Should().NotBe(b);
    }

    [Fact]
    public void Equality_DifferentCurrency_NotEqual()
    {
        var a = Money.Of(3.50m, "USD");
        var b = Money.Of(3.50m, "EUR");
        a.Should().NotBe(b);
    }
}
