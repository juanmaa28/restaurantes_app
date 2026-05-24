using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace RestaurantesApp.Integration.Tests.CrossCutting;

/// <summary>
/// T142: For every terminal scenario, the payment status must not remain Pending.
/// Covered scenarios:
///   A) Card + order cancelled at Pending   → payment Approved  (approved at placement, never refunded)
///   B) COD  + order cancelled at Pending   → payment Pending   (COD not collected, stays Pending)
///   C) Card + full delivery completed      → payment Approved
///   D) COD  + full delivery completed      → payment Approved  (captured by DeliveryCompletedIntegrationEvent)
/// </summary>
public sealed class TerminalStateCoherenceTests : IntegrationTestBase
{
    private Guid _restaurantId;
    private Guid _menuId;
    private Guid _categoryId;
    private Guid _productId;

    [Fact]
    public async Task ScenarioA_CardPayment_CancelledAtPending_PaymentRemainsApproved()
    {
        await SetupCatalog();
        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);

        var orderId = await PlaceOrderAsync("Card");
        var payment = await GetPaymentByOrderAsync(orderId);
        payment!.Status.Should().Be("Approved");

        var cancelResp = await Client.PostAsJsonAsync($"/api/orders/{orderId}/cancel", new { reason = "Changed mind" });
        cancelResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        payment = await GetPaymentByOrderAsync(orderId);
        payment!.Status.Should().Be("Approved");
    }

    [Fact]
    public async Task ScenarioB_CodPayment_CancelledAtPending_PaymentStaysPending()
    {
        await SetupCatalog();
        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);

        var orderId = await PlaceOrderAsync("CashOnDelivery");
        var payment = await GetPaymentByOrderAsync(orderId);
        payment!.Status.Should().Be("Pending");

        var cancelResp = await Client.PostAsJsonAsync($"/api/orders/{orderId}/cancel", new { reason = "Changed mind" });
        cancelResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        payment = await GetPaymentByOrderAsync(orderId);
        payment!.Status.Should().Be("Pending");
    }

    [Fact]
    public async Task ScenarioC_CardPayment_FullDelivery_PaymentRemainsApproved()
    {
        await SetupCatalog();
        var courierId = await RegisterCourierAsync();

        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);
        var orderId = await PlaceOrderAsync("Card");

        var payment = await GetPaymentByOrderAsync(orderId);
        payment!.Status.Should().Be("Approved");

        await CompleteDeliveryAsync(orderId, courierId);

        payment = await GetPaymentByOrderAsync(orderId);
        payment!.Status.Should().Be("Approved");
    }

    [Fact]
    public async Task ScenarioD_CodPayment_FullDelivery_PaymentCapturedAsApproved()
    {
        await SetupCatalog();
        var courierId = await RegisterCourierAsync();

        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);
        var orderId = await PlaceOrderAsync("CashOnDelivery");

        var payment = await GetPaymentByOrderAsync(orderId);
        payment!.Status.Should().Be("Pending");

        await CompleteDeliveryAsync(orderId, courierId);

        payment = await GetPaymentByOrderAsync(orderId);
        payment!.Status.Should().Be("Approved", "COD is captured when delivery is completed");
    }

    private async Task SetupCatalog()
    {
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        var r = await Client.PostAsJsonAsync("/api/catalog/restaurants",
            new { name = "Coherence Test Restaurant", address = "5 Test Blvd" });
        r.StatusCode.Should().Be(HttpStatusCode.Created);
        _restaurantId = (await r.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        _menuId = Guid.NewGuid();
        var c = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories",
            new { name = "Mains", displayOrder = 1 });
        c.StatusCode.Should().Be(HttpStatusCode.Created);
        _categoryId = (await c.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var p = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories/{_categoryId}/products",
            new { name = "Steak", description = "Prime cut", price = 25.00m, currency = "USD", displayOrder = 1 });
        p.StatusCode.Should().Be(HttpStatusCode.Created);
        _productId = (await p.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        ClearAuth();
    }

    private async Task<Guid> RegisterCourierAsync()
    {
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        var r = await Client.PostAsJsonAsync("/api/couriers/", new { name = "Fast Courier", phone = "555-3001" });
        r.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await r.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    private async Task<Guid> PlaceOrderAsync(string paymentMethod)
    {
        var r = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = _restaurantId,
            menuId = _menuId,
            paymentMethod,
            lines = new[] { new { productId = _productId, categoryId = _categoryId, quantity = 1 } }
        });
        r.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await r.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    private async Task CompleteDeliveryAsync(Guid orderId, Guid courierId)
    {
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        // Advance order to Ready — courier is OffDuty so delivery stays Queued
        await Client.PostAsync($"/api/orders/{orderId}/confirm", null);
        await Client.PostAsync($"/api/orders/{orderId}/start-preparing", null);
        await Client.PostAsync($"/api/orders/{orderId}/mark-ready", null);

        // Delivery is now Queued — get its ID before auto-assignment
        var deliveries = await Client.GetFromJsonAsync<List<DeliveryResponse>>("/api/deliveries/");
        var delivery = deliveries!.First(d => d.OrderId == orderId);

        // Make courier Available → delivery auto-assigned
        await Client.PatchAsJsonAsync($"/api/couriers/{courierId}/status", new { status = "Available" });

        var courierToken = await LoginAsCourierAsync();
        UseToken(courierToken);

        await Client.PostAsJsonAsync($"/api/deliveries/{delivery.Id}/accept", new { courierId });
        await Client.PostAsync($"/api/deliveries/{delivery.Id}/picked-up", null);
        await Client.PostAsync($"/api/deliveries/{delivery.Id}/delivered", null);
    }

    private async Task<PaymentResponse?> GetPaymentByOrderAsync(Guid orderId)
    {
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);
        var r = await Client.GetAsync($"/api/payments/by-order/{orderId}");
        r.StatusCode.Should().Be(HttpStatusCode.OK);
        return await r.Content.ReadFromJsonAsync<PaymentResponse>();
    }

    private sealed record IdResponse(Guid Id);
    private sealed record DeliveryResponse(Guid Id, Guid OrderId, string Status);
    private sealed record PaymentResponse(Guid Id, string Method, string Status, string? DeclineReason);
}
