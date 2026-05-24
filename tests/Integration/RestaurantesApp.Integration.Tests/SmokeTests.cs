using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace RestaurantesApp.Integration.Tests;

public sealed class SmokeTests : IntegrationTestBase
{
    [Fact]
    public async Task LoginEndpoint_Exists()
    {
        // Just check the endpoint is reachable (even if credentials are wrong → expect 401, not 404)
        var response = await Client.PostAsJsonAsync("/api/identity/login",
            new { email = "notreal@test.com", password = "wrong" });

        response.StatusCode.Should().NotBe(HttpStatusCode.NotFound,
            because: "the /api/identity/login endpoint must exist");
    }

    [Fact]
    public async Task Login_WithSeedUser_ReturnsToken()
    {
        var response = await Client.PostAsJsonAsync("/api/identity/login",
            new { email = "alice@local", password = "alice123" });

        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.OK, because: $"body: {body}");
        body.Should().Contain("token");
    }

    [Fact]
    public async Task CatalogEndpoints_AreReachable()
    {
        // GET /restaurants is public (AllowAnonymous)
        var response = await Client.GetAsync("/api/catalog/restaurants");
        response.StatusCode.Should().NotBe(HttpStatusCode.NotFound);
    }
}
