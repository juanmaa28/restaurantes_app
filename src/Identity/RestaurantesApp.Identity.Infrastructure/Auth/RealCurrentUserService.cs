using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.Identity.Application.Authorization;

namespace RestaurantesApp.Identity.Infrastructure.Auth;

public sealed class RealCurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public Guid UserId
    {
        get
        {
            var value = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var id) ? id : Guid.Empty;
        }
    }

    public IReadOnlyList<string> Roles =>
        User?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList() ?? [];

    public Guid? RestaurantId
    {
        get
        {
            var value = User?.FindFirstValue("restaurant_id");
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public bool IsAuthenticated =>
        User?.Identity?.IsAuthenticated ?? false;

    public bool HasPermission(string permission) =>
        PermissionMatrix.AnyRoleHasPermission(Roles, permission);
}
