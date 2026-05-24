using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace RestaurantesApp.Integration.Tests.CrossCutting;

/// <summary>
/// T143: GET /orders/{id}/history returns an ordered transition chain
/// with triggeredBy and timestamps populated on every entry.
/// </summary>
public sealed class OrderAuditHistoryTests : IntegrationTestBase
{
    private Guid _restaurantId;
    private Guid _menuId;
    private Guid _categoryId;
    private Guid _productId;

    [Fact]
    public async Task History_AfterConfirmAndPrepare_ContainsOrderedTransitions()
    {
        await SetupCatalog();

        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);

        var orderResp = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = _restaurantId,
            menuId = _menuId,
            paymentMethod = "Card",
            lines = new[] { new { productId = _productId, categoryId = _categoryId, quantity = 1 } }
        });
        orderResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var orderId = (await orderResp.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        await Client.PostAsync($"/api/orders/{orderId}/confirm", null);
        await Client.PostAsync($"/api/orders/{orderId}/start-preparing", null);
        await Client.PostAsync($"/api/orders/{orderId}/mark-ready", null);

        var historyResp = await Client.GetAsync($"/api/orders/{orderId}/history");
        historyResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var history = (await historyResp.Content.ReadFromJsonAsync<List<TransitionDto>>())!;
        history.Should().NotBeNull();
        history.Should().HaveCountGreaterThanOrEqualTo(3,
            because: "confirm + start-preparing + mark-ready each add one transition");

        var froms = history.Select(t => t.From).ToList();
        var tos = history.Select(t => t.To).ToList();

        froms.Should().Contain("Pending");
        tos.Should().Contain("Confirmed");
        froms.Should().Contain("Confirmed");
        tos.Should().Contain("Preparing");
        froms.Should().Contain("Preparing");
        tos.Should().Contain("Ready");

        history.Should().AllSatisfy(t =>
        {
            t.TriggeredBy.Should().NotBe(Guid.Empty, because: "every transition must record who triggered it");
            t.At.Should().BeAfter(DateTimeOffset.UtcNow.AddMinutes(-5));
        });
    }

    [Fact]
    public async Task History_CancelledOrder_ContainsCancelTransition()
    {
        await SetupCatalog();

        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);

        var orderResp = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = _restaurantId,
            menuId = _menuId,
            paymentMethod = "Card",
            lines = new[] { new { productId = _productId, categoryId = _categoryId, quantity = 1 } }
        });
        orderResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var orderId = (await orderResp.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var cancelResp = await Client.PostAsJsonAsync(
            $"/api/orders/{orderId}/cancel", new { reason = "Test cancel" });
        cancelResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var historyResp = await Client.GetAsync($"/api/orders/{orderId}/history");
        var history = await historyResp.Content.ReadFromJsonAsync<List<TransitionDto>>();
        history.Should().NotBeNull();

        history!.Should().Contain(t => t.To == "Cancelled",
            because: "cancellation must appear in the audit trail");
    }

    private async Task SetupCatalog()
    {
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        var r = await Client.PostAsJsonAsync("/api/catalog/restaurants",
            new { name = "Audit Test Restaurant", address = "7 Audit Ln" });
        r.StatusCode.Should().Be(HttpStatusCode.Created);
        _restaurantId = (await r.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        _menuId = Guid.NewGuid();
        var c = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories",
            new { name = "Items", displayOrder = 1 });
        c.StatusCode.Should().Be(HttpStatusCode.Created);
        _categoryId = (await c.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var p = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories/{_categoryId}/products",
            new { name = "Pasta", description = "Fresh pasta", price = 15.00m, currency = "USD", displayOrder = 1 });
        p.StatusCode.Should().Be(HttpStatusCode.Created);
        _productId = (await p.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        ClearAuth();
    }

    private sealed record IdResponse(Guid Id);
    private sealed record TransitionDto(string From, string To, string? Reason, Guid TriggeredBy, DateTimeOffset At);
}
