using System.Net;
using System.Net.Http.Json;
using RestaurantesApp.Ordering.Application.Abstractions;

namespace RestaurantesApp.Ordering.Infrastructure.Clients;

public sealed class HttpCatalogClient : ICatalogClient
{
    private readonly HttpClient _http;

    public HttpCatalogClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<ProductInfo?> GetProductAsync(
        Guid restaurantId, Guid menuId, Guid categoryId, Guid productId,
        CancellationToken cancellationToken = default)
    {
        var url = $"api/catalog/restaurants/{restaurantId}/menus/{menuId}/categories/{categoryId}/products/{productId}";
        var response = await _http.GetAsync(url, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductInfo>(cancellationToken: cancellationToken);
    }
}
