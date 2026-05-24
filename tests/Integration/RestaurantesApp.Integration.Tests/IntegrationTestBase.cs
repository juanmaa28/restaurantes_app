using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using RestaurantesApp.Catalog.Infrastructure.Persistence;
using RestaurantesApp.Delivery.Infrastructure.Persistence;
using RestaurantesApp.Identity.Infrastructure.Persistence;
using RestaurantesApp.Identity.Infrastructure.Tokens;
using RestaurantesApp.Ordering.Infrastructure.Persistence;
using RestaurantesApp.Payments.Infrastructure.Persistence;

namespace RestaurantesApp.Integration.Tests;

/// <summary>
/// Each test class that inherits this gets its own WebApplicationFactory (fresh in-memory state).
/// Development seed runs on startup, providing admin@local, alice@local, bob@local,
/// courier1@local, courier2@local as known users.
/// </summary>
public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected readonly WebApplicationFactory<Program> Factory;
    protected readonly HttpClient Client;

    protected IntegrationTestBase()
    {
        Factory = new WebApplicationFactory<Program>();
        Client = Factory.CreateClient();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync()
    {
        Client.Dispose();
        Factory.Dispose();
        return Task.CompletedTask;
    }

    protected async Task<string> LoginAsync(string email, string password)
    {
        var response = await Client.PostAsJsonAsync("/api/identity/login",
            new { email, password });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return body!.Token;
    }

    protected async Task<string> LoginAsAdminAsync() =>
        await LoginAsync("admin@local", "admin123");

    protected async Task<string> LoginAsCourierAsync() =>
        await LoginAsync("courier1@local", "courier1pw");

    protected void UseToken(string token) =>
        Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

    protected void ClearAuth() =>
        Client.DefaultRequestHeaders.Authorization = null;

    private sealed record LoginResponse(string Token);
}
