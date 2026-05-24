namespace RestaurantesApp.BuildingBlocks.Infrastructure.Authentication;

public sealed class RemoteBearerOptions
{
    public const string SectionName = "RemoteAuth";

    /// <summary>Base URL of the Identity service, e.g. http://identity-api:8085</summary>
    public string IdentityServiceUrl { get; set; } = "http://localhost:8085";

    /// <summary>Cache TTL for validated tokens (seconds).</summary>
    public int CacheTtlSeconds { get; set; } = 60;
}
