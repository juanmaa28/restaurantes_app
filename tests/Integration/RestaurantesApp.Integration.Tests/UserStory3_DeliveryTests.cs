using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace RestaurantesApp.Integration.Tests;

/// <summary>
/// US3: Delivery Assignment and Tracking.
/// Covers: full lifecycle, queued with no couriers, courier rejects assignment.
/// </summary>
public sealed class UserStory3_DeliveryTests : IntegrationTestBase
{
    private Guid _restaurantId;
    private Guid _menuId;
    private Guid _categoryId;
    private Guid _productId;

    [Fact]
    public async Task ScenarioA_FullDeliveryLifecycle_Assigned_To_Completed()
    {
        // Admin registers a courier aggregate (OffDuty)
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        var registerResp = await Client.PostAsJsonAsync("/api/couriers/",
            new { name = "Diego", phone = "555-0001" });
        registerResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var courierId = (await registerResp.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        await SetupRestaurantWithProduct();

        // Alice places order
        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);
        var orderId = await PlaceOrderAsync();

        // Admin advances order to Ready (delivery created but Queued — courier OffDuty)
        var adminTok = await LoginAsAdminAsync();
        UseToken(adminTok);
        await AdvanceToReadyAsync(orderId);

        // Delivery should be queued
        var queued = await GetQueuedDeliveriesAsync();
        queued.Should().ContainSingle(d => d.OrderId == orderId);
        var deliveryId = queued.First(d => d.OrderId == orderId).Id;

        // Any authenticated user can change courier status — use admin
        var statusResp = await Client.PatchAsJsonAsync(
            $"/api/couriers/{courierId}/status", new { status = "Available" });
        statusResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var delivery = await GetDeliveryAsync(deliveryId);
        delivery!.Status.Should().Be("Assigned");
        delivery.AssignedCourierId.Should().Be(courierId);

        // Courier accepts (Assigned → Busy) — requires Courier role
        var courierToken = await LoginAsCourierAsync();
        UseToken(courierToken);

        var acceptResp = await Client.PostAsJsonAsync(
            $"/api/deliveries/{deliveryId}/accept", new { courierId });
        acceptResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Pick up
        var pickupResp = await Client.PostAsync($"/api/deliveries/{deliveryId}/picked-up", null);
        pickupResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        delivery = await GetDeliveryAsync(deliveryId);
        delivery!.Status.Should().Be("PickedUp");

        // Delivered
        var deliveredResp = await Client.PostAsync($"/api/deliveries/{deliveryId}/delivered", null);
        deliveredResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        delivery = await GetDeliveryAsync(deliveryId);
        delivery!.Status.Should().Be("Completed");
    }

    [Fact]
    public async Task ScenarioB_NoAvailableCourier_DeliveryStaysQueued()
    {
        await SetupRestaurantWithProduct();

        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);
        var orderId = await PlaceOrderAsync();

        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);
        await AdvanceToReadyAsync(orderId);

        var queued = await GetQueuedDeliveriesAsync();
        queued.Should().ContainSingle(d => d.OrderId == orderId);
        queued.First(d => d.OrderId == orderId).Status.Should().Be("Queued");
    }

    [Fact]
    public async Task ScenarioC_CourierRejectsAssignment_DeliveryReleasedAndCourierFree()
    {
        // Admin registers courier (OffDuty)
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        var r1 = await Client.PostAsJsonAsync("/api/couriers/", new { name = "Maria", phone = "555-0002" });
        r1.StatusCode.Should().Be(HttpStatusCode.Created);
        var courierId = (await r1.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        await SetupRestaurantWithProduct();

        // Alice places order
        var customerToken = await LoginAsync("alice@local", "alice123");
        UseToken(customerToken);
        var orderId = await PlaceOrderAsync();

        // Admin advances to Ready while courier is OffDuty → delivery stays Queued
        adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);
        await AdvanceToReadyAsync(orderId);

        var queued = await GetQueuedDeliveriesAsync();
        var deliveryId = queued.First(d => d.OrderId == orderId).Id;

        // Courier goes Available → delivery auto-assigned (admin can change status)
        await Client.PatchAsJsonAsync($"/api/couriers/{courierId}/status", new { status = "Available" });

        var delivery = await GetDeliveryAsync(deliveryId);
        delivery!.Status.Should().Be("Assigned");

        // Courier rejects — delivery cycles through ReQueued and gets re-assigned
        var courierToken = await LoginAsCourierAsync();
        UseToken(courierToken);

        var rejectResp = await Client.PostAsJsonAsync(
            $"/api/deliveries/{deliveryId}/reject",
            new { courierId, reason = "Too far" });
        rejectResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Delivery must not be in a terminal state after rejection
        delivery = await GetDeliveryAsync(deliveryId);
        delivery!.Status.Should().BeOneOf("Assigned", "ReQueued", "PickedUp");

        // No deliveries should remain in the queued list (re-assigned immediately since courier is available)
        var afterReject = await GetQueuedDeliveriesAsync();
        afterReject.Should().NotContain(d => d.Id == deliveryId);
    }

    private async Task SetupRestaurantWithProduct()
    {
        var adminToken = await LoginAsAdminAsync();
        UseToken(adminToken);

        var createResp = await Client.PostAsJsonAsync("/api/catalog/restaurants",
            new { name = "Delivery Test Restaurant", address = "3 Test Ave" });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        _restaurantId = (await createResp.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        _menuId = Guid.NewGuid();
        var catResp = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories",
            new { name = "Mains", displayOrder = 1 });
        catResp.StatusCode.Should().Be(HttpStatusCode.Created);
        _categoryId = (await catResp.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        var prodResp = await Client.PostAsJsonAsync(
            $"/api/catalog/restaurants/{_restaurantId}/menus/{_menuId}/categories/{_categoryId}/products",
            new { name = "Chicken Wings", description = "Crispy wings", price = 9.00m, currency = "USD", displayOrder = 1 });
        prodResp.StatusCode.Should().Be(HttpStatusCode.Created);
        _productId = (await prodResp.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        ClearAuth();
    }

    private async Task<Guid> PlaceOrderAsync()
    {
        var response = await Client.PostAsJsonAsync("/api/orders/", new
        {
            restaurantId = _restaurantId,
            menuId = _menuId,
            paymentMethod = "Card",
            lines = new[] { new { productId = _productId, categoryId = _categoryId, quantity = 1 } }
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    private async Task AdvanceToReadyAsync(Guid orderId)
    {
        var confirm = await Client.PostAsync($"/api/orders/{orderId}/confirm", null);
        confirm.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var prep = await Client.PostAsync($"/api/orders/{orderId}/start-preparing", null);
        prep.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var ready = await Client.PostAsync($"/api/orders/{orderId}/mark-ready", null);
        ready.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private async Task<DeliveryResponse?> GetDeliveryAsync(Guid deliveryId)
    {
        var response = await Client.GetAsync($"/api/deliveries/{deliveryId}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<DeliveryResponse>();
    }

    private async Task<IReadOnlyList<DeliveryResponse>> GetQueuedDeliveriesAsync()
    {
        var response = await Client.GetAsync("/api/deliveries/");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<List<DeliveryResponse>>())!;
    }

    private sealed record IdResponse(Guid Id);
    private sealed record DeliveryResponse(
        Guid Id, Guid OrderId, Guid RestaurantId,
        string Status, Guid? AssignedCourierId,
        DateTimeOffset QueuedAt, DateTimeOffset? AssignedAt,
        DateTimeOffset? PickedUpAt, DateTimeOffset? CompletedAt);
}
