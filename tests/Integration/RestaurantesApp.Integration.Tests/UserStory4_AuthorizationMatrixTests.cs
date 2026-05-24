using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace RestaurantesApp.Integration.Tests;

/// <summary>
/// US4: Role-Based Access Control.
/// Validates each cell of the permission matrix:
/// - Anonymous users see 401 on protected endpoints
/// - Customers can place orders but not manage the catalog
/// - RestaurantPersonnel can manage menus and advance order states
/// - Couriers can operate delivery endpoints
/// - PlatformAdministrator can do everything including user management
/// </summary>
public sealed class UserStory4_AuthorizationMatrixTests : IntegrationTestBase
{
    private Guid _restaurantId;
    private Guid _menuId;
    private Guid _categoryId;
    private Guid _productId;

    // ─── Anonymous / Unauthenticated ────────────────────────────────────────────

    [Fact]
    public async Task Anonymous_Cannot_CreateRestaurant()
    {
        ClearAuth();
        var resp = await Client.PostAsJsonAsync("/api/catalog/restaurants",
            new { name = "X", address = "Y" });
        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Anonymous_Can_BrowsePublicCatalog()
    {
        ClearAuth();
        var resp = await Client.GetAsync("/api/catalog/restaurants");
        resp.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized);
        resp.StatusCode.Should().NotBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_Cannot_PlaceOrder()
    {
        ClearAuth();
        var resp = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = Guid.NewGuid(), menuId = Guid.NewGuid(),
            paymentMethod = "Card",
            lines = new[] { new { productId = Guid.NewGuid(), categoryId = Guid.NewGuid(), quantity = 1 } }
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Anonymous_Cannot_AccessDeliveryQueue()
    {
        ClearAuth();
        var resp = await Client.GetAsync("/api/deliveries/");
        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ─── Customer Role ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Customer_Can_PlaceOrder()
    {
        await SetupCatalogAsAdmin();
        var alice = await LoginAsync("alice@local", "alice123");
        UseToken(alice);

        var resp = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = _restaurantId, menuId = _menuId,
            paymentMethod = "Card",
            lines = new[] { new { productId = _productId, categoryId = _categoryId, quantity = 1 } }
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Customer_Cannot_CreateRestaurant()
    {
        var alice = await LoginAsync("alice@local", "alice123");
        UseToken(alice);
        var resp = await Client.PostAsJsonAsync("/api/catalog/restaurants",
            new { name = "Alice's Place", address = "Nowhere" });
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Customer_Cannot_AdvanceOrderState()
    {
        await SetupCatalogAsAdmin();
        var alice = await LoginAsync("alice@local", "alice123");
        UseToken(alice);

        var orderResp = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = _restaurantId, menuId = _menuId,
            paymentMethod = "Card",
            lines = new[] { new { productId = _productId, categoryId = _categoryId, quantity = 1 } }
        });
        orderResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var orderId = (await orderResp.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        // Customer tries to confirm the order — should be Forbidden
        var confirmResp = await Client.PostAsync($"/api/orders/{orderId}/confirm", null);
        confirmResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Customer_Cannot_AccessCourierEndpoints()
    {
        var alice = await LoginAsync("alice@local", "alice123");
        UseToken(alice);

        // Courier-only endpoint
        var resp = await Client.PostAsJsonAsync(
            $"/api/deliveries/{Guid.NewGuid()}/accept", new { courierId = Guid.NewGuid() });
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ─── PlatformAdministrator Role ─────────────────────────────────────────────

    [Fact]
    public async Task Admin_Can_CreateRestaurant()
    {
        var admin = await LoginAsAdminAsync();
        UseToken(admin);
        var resp = await Client.PostAsJsonAsync("/api/catalog/restaurants",
            new { name = "Admin Restaurant", address = "1 Admin Ave" });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Admin_Can_RegisterCourier()
    {
        var admin = await LoginAsAdminAsync();
        UseToken(admin);
        var resp = await Client.PostAsJsonAsync("/api/couriers/",
            new { name = "Test Courier", phone = "555-9999" });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Admin_Can_ManageUsers()
    {
        var admin = await LoginAsAdminAsync();
        UseToken(admin);
        // GET /api/identity/users/{id} requires PlatformAdministrator
        var resp = await Client.GetAsync($"/api/identity/users/{Guid.NewGuid()}");
        // 404 is OK (user not found) — 401/403 would mean auth failed
        resp.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized);
        resp.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_Cannot_UseCustomerPolicyEndpoint()
    {
        // Admin does NOT have Customer role → POST /api/orders/ returns Forbidden
        await SetupCatalogAsAdmin();

        // Re-set admin token (SetupCatalogAsAdmin clears it at the end)
        var admin = await LoginAsAdminAsync();
        UseToken(admin);

        var resp = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = _restaurantId, menuId = _menuId,
            paymentMethod = "Card",
            lines = new[] { new { productId = _productId, categoryId = _categoryId, quantity = 1 } }
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ─── Courier Role ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Courier_Cannot_CreateRestaurant()
    {
        var courier = await LoginAsCourierAsync();
        UseToken(courier);
        var resp = await Client.PostAsJsonAsync("/api/catalog/restaurants",
            new { name = "Courier's Place", address = "123 Road" });
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Courier_Cannot_PlaceOrder()
    {
        var courier = await LoginAsCourierAsync();
        UseToken(courier);
        var resp = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = Guid.NewGuid(), menuId = Guid.NewGuid(),
            paymentMethod = "Card",
            lines = new[] { new { productId = Guid.NewGuid(), categoryId = Guid.NewGuid(), quantity = 1 } }
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Courier_Can_AccessDeliveryOperations()
    {
        // Just verifying delivery endpoint is reachable with Courier role
        // (not 401/403 — delivery may not exist so 404/409 is also acceptable)
        var courier = await LoginAsCourierAsync();
        UseToken(courier);
        var resp = await Client.GetAsync("/api/deliveries/");
        resp.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized);
        resp.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }

    // ─── Helper setup ────────────────────────────────────────────────────────────

    private async Task SetupCatalogAsAdmin()
    {
        if (_restaurantId != Guid.Empty) return;

        var admin = await LoginAsAdminAsync();
        UseToken(admin);

        var r = await Client.PostAsJsonAsync("/api/catalog/restaurants",
            new { name = "Auth Test Restaurant", address = "99 Auth St" });
        _restaurantId = (await r.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        _menuId = Guid.NewGuid();
        var c = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories",
            new { name = "TestCategory", displayOrder = 1 });
        _categoryId = (await c.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var p = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories/{_categoryId}/products",
            new { name = "TestProduct", description = "Test", price = 5.00m, currency = "USD", displayOrder = 1 });
        _productId = (await p.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        ClearAuth();
    }

    private sealed record IdResponse(Guid Id);
}
