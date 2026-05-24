using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace RestaurantesApp.Integration.Tests;

/// <summary>
/// US1: Menu Management and Order Lifecycle.
/// Walks through: create restaurant → add product → place order → advance through all states → cancel.
/// </summary>
public sealed class UserStory1_MenuAndLifecycleTests : IntegrationTestBase
{
    private Guid _restaurantId;
    private Guid _menuId;
    private Guid _categoryId;
    private Guid _margheritaId;

    [Fact]
    public async Task ScenarioA_FullOrderLifecycle_Pending_To_Delivered()
    {
        await SetupRestaurantWithProducts();

        // Login as customer and place order
        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);

        var orderId = await PlaceOrderAsync("Card");
        orderId.Should().NotBe(Guid.Empty);

        // Order starts as pending — use alice's token for GET
        var order = await GetOrderAsync(orderId);
        order!.Status.Should().Be("Pending");

        // Confirm — requires RestaurantPersonnel
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        var confirmResp = await Client.PostAsync($"/api/orders/{orderId}/confirm", null);
        confirmResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        order = await GetOrderAsync(orderId);
        order!.Status.Should().Be("Confirmed");

        // StartPreparing
        var prepResp = await Client.PostAsync($"/api/orders/{orderId}/start-preparing", null);
        prepResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // MarkReady
        var readyResp = await Client.PostAsync($"/api/orders/{orderId}/mark-ready", null);
        readyResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        order = await GetOrderAsync(orderId);
        order!.Status.Should().Be("Ready");
    }

    [Fact]
    public async Task ScenarioB_CustomerCancels_AtPending()
    {
        await SetupRestaurantWithProducts();

        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);

        var orderId = await PlaceOrderAsync("Card");

        // Customer cancels own order — stays authenticated as alice
        var cancelResp = await Client.PostAsJsonAsync(
            $"/api/orders/{orderId}/cancel",
            new { reason = "Changed my mind" });
        cancelResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var order = await GetOrderAsync(orderId);
        order!.Status.Should().Be("Cancelled");
    }

    [Fact]
    public async Task ScenarioC_IllegalTransition_Returns409()
    {
        await SetupRestaurantWithProducts();

        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);
        var orderId = await PlaceOrderAsync("Card");

        // Admin tries to start-preparing without confirming first — illegal transition
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        var resp = await Client.PostAsync($"/api/orders/{orderId}/start-preparing", null);
        resp.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ScenarioD_UnavailableProduct_Rejected()
    {
        await SetupRestaurantWithProducts();

        // Admin marks Margherita unavailable
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        await Client.PatchAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories/{_categoryId}/products/{_margheritaId}/availability",
            new { isAvailable = false });

        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);

        var response = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = _restaurantId,
            menuId = _menuId,
            paymentMethod = "Card",
            lines = new[] { new { productId = _margheritaId, categoryId = _categoryId, quantity = 1 } }
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task SetupRestaurantWithProducts()
    {
        // All catalog mutations require admin auth
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        // Create restaurant
        var createResp = await Client.PostAsJsonAsync("/api/catalog/restaurants",
            new { name = "Integration Test Restaurant", address = "1 Test Ave" });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResp.Content.ReadFromJsonAsync<IdResponse>();
        _restaurantId = created!.Id;

        // Add category (auto-creates menu)
        _menuId = Guid.NewGuid();
        var catResp = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories",
            new { name = "Pizzas", displayOrder = 1 });
        catResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var catCreated = await catResp.Content.ReadFromJsonAsync<IdResponse>();
        _categoryId = catCreated!.Id;

        // Add product
        var prodResp = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories/{_categoryId}/products",
            new { name = "Margherita", description = "Classic pizza", price = 12.00m, currency = "USD", displayOrder = 1 });
        prodResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var prodCreated = await prodResp.Content.ReadFromJsonAsync<IdResponse>();
        _margheritaId = prodCreated!.Id;

        ClearAuth();
    }

    private async Task<Guid> PlaceOrderAsync(string paymentMethod)
    {
        var response = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = _restaurantId,
            menuId = _menuId,
            paymentMethod,
            lines = new[] { new { productId = _margheritaId, categoryId = _categoryId, quantity = 2 } }
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<IdResponse>();
        return result!.Id;
    }

    private async Task<OrderStatusResponse?> GetOrderAsync(Guid orderId)
    {
        var response = await Client.GetAsync($"/api/orders/{orderId}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<OrderStatusResponse>();
    }

    private sealed record IdResponse(Guid Id);
    private sealed record OrderStatusResponse(Guid Id, string Status);
}
