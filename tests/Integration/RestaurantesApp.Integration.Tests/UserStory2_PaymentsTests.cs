using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace RestaurantesApp.Integration.Tests;

/// <summary>
/// US2: Payment Processing.
/// Covers: Card auto-approved, Card declined, COD stays pending, refund flow.
/// </summary>
public sealed class UserStory2_PaymentsTests : IntegrationTestBase
{
    private Guid _restaurantId;
    private Guid _menuId;
    private Guid _categoryId;
    private Guid _productId;

    [Fact]
    public async Task ScenarioA_CardPayment_AutoApproved()
    {
        await SetupRestaurantWithProduct();
        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);

        var orderId = await PlaceOrderAsync("Card");

        var payment = await GetPaymentByOrderAsync(orderId);
        payment.Should().NotBeNull();
        payment!.Status.Should().Be("Approved");
        payment.Method.Should().Be("Card");
        payment.OrderId.Should().Be(orderId);
    }

    [Fact]
    public async Task ScenarioB_CardPayment_Declined_WhenAuthorizerConfigured()
    {
        await SetupRestaurantWithProduct();

        // Configure authorizer to decline Card payments
        var configResp = await Client.PostAsJsonAsync("/__dev/payments/authorizer/configure",
            new { paymentMethod = "Card", approve = false, declineReason = "Test decline" });
        configResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);

        var orderId = await PlaceOrderAsync("Card");

        var payment = await GetPaymentByOrderAsync(orderId);
        payment.Should().NotBeNull();
        payment!.Status.Should().Be("Declined");
        payment.DeclineReason.Should().Be("Test decline");
    }

    [Fact]
    public async Task ScenarioC_CashOnDelivery_StaysPending()
    {
        await SetupRestaurantWithProduct();
        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);

        var orderId = await PlaceOrderAsync("CashOnDelivery");

        var payment = await GetPaymentByOrderAsync(orderId);
        payment.Should().NotBeNull();
        payment!.Status.Should().Be("Pending");
        payment.Method.Should().Be("CashOnDelivery");
    }

    [Fact]
    public async Task ScenarioD_Refund_ApprovedPayment()
    {
        await SetupRestaurantWithProduct();
        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);

        var orderId = await PlaceOrderAsync("Card");
        var payment = await GetPaymentByOrderAsync(orderId);
        payment.Should().NotBeNull();
        payment!.Status.Should().Be("Approved");

        // Refund requires RestaurantPersonnel
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);
        var refundResp = await Client.PostAsync($"/api/payments/{payment.Id}/refund", null);
        refundResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var refunded = await GetPaymentAsync(payment.Id);
        refunded!.Status.Should().Be("Refunded");
    }

    [Fact]
    public async Task ScenarioE_Refund_PendingPayment_Returns400()
    {
        await SetupRestaurantWithProduct();
        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);

        var orderId = await PlaceOrderAsync("CashOnDelivery");
        var payment = await GetPaymentByOrderAsync(orderId);
        payment!.Status.Should().Be("Pending");

        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);
        var refundResp = await Client.PostAsync($"/api/payments/{payment.Id}/refund", null);
        refundResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task SetupRestaurantWithProduct()
    {
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        var createResp = await Client.PostAsJsonAsync("/api/catalog/restaurants",
            new { name = "Payment Test Restaurant", address = "2 Test Ave" });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResp.Content.ReadFromJsonAsync<IdResponse>();
        _restaurantId = created!.Id;

        _menuId = Guid.NewGuid();
        var catResp = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories",
            new { name = "Burgers", displayOrder = 1 });
        catResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var catCreated = await catResp.Content.ReadFromJsonAsync<IdResponse>();
        _categoryId = catCreated!.Id;

        var prodResp = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories/{_categoryId}/products",
            new { name = "Classic Burger", description = "Beef burger", price = 10.00m, currency = "USD", displayOrder = 1 });
        prodResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var prodCreated = await prodResp.Content.ReadFromJsonAsync<IdResponse>();
        _productId = prodCreated!.Id;

        ClearAuth();
    }

    private async Task<Guid> PlaceOrderAsync(string paymentMethod)
    {
        var response = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = _restaurantId,
            menuId = _menuId,
            paymentMethod,
            lines = new[] { new { productId = _productId, categoryId = _categoryId, quantity = 1 } }
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<IdResponse>();
        return result!.Id;
    }

    private async Task<PaymentResponse?> GetPaymentByOrderAsync(Guid orderId)
    {
        var response = await Client.GetAsync($"/api/payments/by-order/{orderId}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<PaymentResponse>();
    }

    private async Task<PaymentResponse?> GetPaymentAsync(Guid paymentId)
    {
        var response = await Client.GetAsync($"/api/payments/{paymentId}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<PaymentResponse>();
    }

    private sealed record IdResponse(Guid Id);
    private sealed record PaymentResponse(
        Guid Id, Guid OrderId, Guid CustomerId,
        decimal Amount, string Currency,
        string Method, string Status,
        string? DeclineReason,
        DateTimeOffset CreatedAt, DateTimeOffset? ProcessedAt);
}
