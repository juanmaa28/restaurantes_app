using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace RestaurantesApp.Integration.Tests.CrossCutting;

/// <summary>
/// T144: Every supported payment method exercised end-to-end.
/// Card   → auto-approved at order placement.
/// CashOnDelivery → stays Pending until delivery; captured as Approved on completion.
/// </summary>
public sealed class PaymentMethodsCoverageTests : IntegrationTestBase
{
    private Guid _restaurantId;
    private Guid _menuId;
    private Guid _categoryId;
    private Guid _productId;

    [Theory]
    [InlineData("Card", "Approved")]
    [InlineData("CashOnDelivery", "Pending")]
    public async Task PlaceOrder_WithPaymentMethod_ProducesExpectedInitialStatus(
        string paymentMethod, string expectedInitialStatus)
    {
        await SetupCatalog();
        var token = await LoginAsync("alice@local", "alice123");
        UseToken(token);

        var r = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = _restaurantId,
            menuId = _menuId,
            paymentMethod,
            lines = new[] { new { productId = _productId, categoryId = _categoryId, quantity = 1 } }
        });
        r.StatusCode.Should().Be(HttpStatusCode.Created);
        var orderId = (await r.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);
        var payment = await Client.GetFromJsonAsync<PaymentDto>($"/api/payments/by-order/{orderId}");

        payment.Should().NotBeNull();
        payment!.Status.Should().Be(expectedInitialStatus);
        payment.Method.Should().Be(paymentMethod);
    }

    [Fact]
    public async Task CodOrder_AfterFullDelivery_PaymentBecomesApproved()
    {
        await SetupCatalog();
        var courierId = await RegisterCourierAsync();

        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);

        var r = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = _restaurantId,
            menuId = _menuId,
            paymentMethod = "CashOnDelivery",
            lines = new[] { new { productId = _productId, categoryId = _categoryId, quantity = 2 } }
        });
        r.StatusCode.Should().Be(HttpStatusCode.Created);
        var orderId = (await r.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        // Advance while courier is still OffDuty so delivery stays Queued
        await Client.PostAsync($"/api/orders/{orderId}/confirm", null);
        await Client.PostAsync($"/api/orders/{orderId}/start-preparing", null);
        await Client.PostAsync($"/api/orders/{orderId}/mark-ready", null);

        // Get delivery from queue before auto-assignment
        var deliveries = await Client.GetFromJsonAsync<List<DeliveryDto>>("/api/deliveries/");
        var delivery = deliveries!.First(d => d.OrderId == orderId);

        // Now make courier Available → auto-assigns the delivery
        await Client.PatchAsJsonAsync($"/api/couriers/{courierId}/status", new { status = "Available" });

        var courierToken = await LoginAsCourierAsync();
        UseToken(courierToken);
        await Client.PostAsJsonAsync($"/api/deliveries/{delivery.Id}/accept", new { courierId });
        await Client.PostAsync($"/api/deliveries/{delivery.Id}/picked-up", null);
        await Client.PostAsync($"/api/deliveries/{delivery.Id}/delivered", null);

        var adminToken2 = await LoginAsAdminAsync();
        UseToken(adminToken2);
        var payment = await Client.GetFromJsonAsync<PaymentDto>($"/api/payments/by-order/{orderId}");
        payment!.Status.Should().Be("Approved");
    }

    [Fact]
    public async Task CardOrder_DeclinedByAuthorizer_ProducesDeclinedPayment()
    {
        await SetupCatalog();

        var configResp = await Client.PostAsJsonAsync("/__dev/payments/authorizer/configure",
            new { paymentMethod = "Card", approve = false, declineReason = "Insufficient funds" });
        configResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);
        var r = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = _restaurantId,
            menuId = _menuId,
            paymentMethod = "Card",
            lines = new[] { new { productId = _productId, categoryId = _categoryId, quantity = 1 } }
        });
        r.StatusCode.Should().Be(HttpStatusCode.Created);
        var orderId = (await r.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);
        var payment = await Client.GetFromJsonAsync<PaymentDto>($"/api/payments/by-order/{orderId}");
        payment!.Status.Should().Be("Declined");
        payment.DeclineReason.Should().Be("Insufficient funds");
    }

    private async Task SetupCatalog()
    {
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        var r = await Client.PostAsJsonAsync("/api/catalog/restaurants",
            new { name = "Payment Coverage Restaurant", address = "44 Coverage Rd" });
        r.StatusCode.Should().Be(HttpStatusCode.Created);
        _restaurantId = (await r.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        _menuId = Guid.NewGuid();
        var c = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories",
            new { name = "Food", displayOrder = 1 });
        c.StatusCode.Should().Be(HttpStatusCode.Created);
        _categoryId = (await c.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var p = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories/{_categoryId}/products",
            new { name = "Burger", description = "Beef", price = 10.00m, currency = "USD", displayOrder = 1 });
        p.StatusCode.Should().Be(HttpStatusCode.Created);
        _productId = (await p.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        ClearAuth();
    }

    private async Task<Guid> RegisterCourierAsync()
    {
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);
        var r = await Client.PostAsJsonAsync("/api/couriers/", new { name = "Coverage Courier", phone = "555-4001" });
        r.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await r.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    private sealed record IdResponse(Guid Id);
    private sealed record PaymentDto(Guid Id, string Method, string Status, string? DeclineReason);
    private sealed record DeliveryDto(Guid Id, Guid OrderId, string Status);
}
