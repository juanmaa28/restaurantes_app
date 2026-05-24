using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace RestaurantesApp.BuildingBlocks.Infrastructure.Authentication;

public sealed class RemoteBearerAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IHttpClientFactory httpClientFactory,
    IOptions<RemoteBearerOptions> remoteOptions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private static readonly ConcurrentDictionary<string, (DateTimeOffset ExpiresAt, ClaimsPrincipal Principal)> Cache = new();
    private readonly RemoteBearerOptions _remoteOptions = remoteOptions.Value;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authHeader = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var token = authHeader["Bearer ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(token)) return AuthenticateResult.Fail("Missing token.");

        var now = DateTimeOffset.UtcNow;
        if (Cache.TryGetValue(token, out var cached) && cached.ExpiresAt > now)
            return AuthenticateResult.Success(new AuthenticationTicket(cached.Principal, Scheme.Name));

        var client = httpClientFactory.CreateClient("identity");
        if (client.BaseAddress is null)
            client.BaseAddress = new Uri(_remoteOptions.IdentityServiceUrl);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/identity/me");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, Context.RequestAborted);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Identity service unreachable");
            return AuthenticateResult.Fail("Identity service unavailable.");
        }

        if (!response.IsSuccessStatusCode)
            return AuthenticateResult.Fail("Invalid or expired token.");

        var userInfo = await response.Content.ReadFromJsonAsync<RemoteUserInfo>(cancellationToken: Context.RequestAborted);
        if (userInfo is null)
            return AuthenticateResult.Fail("Empty introspection response.");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userInfo.Id.ToString()),
            new(ClaimTypes.Email, userInfo.Email ?? string.Empty),
        };
        foreach (var role in userInfo.Roles ?? [])
            claims.Add(new Claim(ClaimTypes.Role, role));
        if (userInfo.RestaurantId.HasValue)
            claims.Add(new Claim("restaurant_id", userInfo.RestaurantId.Value.ToString()));

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);

        Cache[token] = (now.AddSeconds(_remoteOptions.CacheTtlSeconds), principal);

        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }

    private sealed record RemoteUserInfo(Guid Id, string? Email, IReadOnlyList<string>? Roles, Guid? RestaurantId);
}
