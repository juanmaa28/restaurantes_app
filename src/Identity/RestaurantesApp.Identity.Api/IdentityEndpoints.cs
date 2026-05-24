using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using RestaurantesApp.Identity.Application.Authentication.Commands;
using RestaurantesApp.Identity.Application.Users.Commands;
using RestaurantesApp.Identity.Application.Users.Queries;
using RestaurantesApp.Identity.Domain.ValueObjects;

namespace RestaurantesApp.Identity.Api;

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identity");

        group.MapPost("/register", [AllowAnonymous] async (
            RegisterRequest req, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new RegisterCustomerCommand(req.Email, req.Password), ct);
            return result.IsSuccess
                ? Results.Created($"/api/identity/users/{result.Value}", new { id = result.Value })
                : Results.Problem(result.Error, statusCode: 400);
        });

        group.MapPost("/login", [AllowAnonymous] async (
            LoginRequest req, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new LoginCommand(req.Email, req.Password), ct);
            return result.IsSuccess
                ? Results.Ok(new { token = result.Value!.Token, userId = result.Value.UserId, roles = result.Value.Roles })
                : Results.Problem(result.Error, statusCode: 401);
        });

        group.MapPost("/logout", async (
            LogoutRequest req, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new LogoutCommand(req.Token), ct);
            return Results.NoContent();
        }).RequireAuthorization();

        group.MapGet("/me", async (ISender sender, CancellationToken ct) =>
        {
            var user = await sender.Send(new GetCurrentUserQuery(), ct);
            return user is null ? Results.Unauthorized() : Results.Ok(user);
        }).RequireAuthorization();

        group.MapGet("/users/{userId:guid}", async (
            Guid userId, ISender sender, CancellationToken ct) =>
        {
            var user = await sender.Send(new GetUserByIdQuery(userId), ct);
            return user is null ? Results.NotFound() : Results.Ok(user);
        }).RequireAuthorization(RoleName.PlatformAdministrator);

        group.MapPost("/users", async (
            CreateUserRequest req, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(
                new CreateUserCommand(req.Email, req.Password, req.Roles, req.RestaurantId), ct);
            return result.IsSuccess
                ? Results.Created($"/api/identity/users/{result.Value}", new { id = result.Value })
                : Results.Problem(result.Error, statusCode: 400);
        }).RequireAuthorization(RoleName.PlatformAdministrator);

        group.MapPatch("/users/{userId:guid}/roles", async (
            Guid userId, ChangeRolesRequest req, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(
                new ChangeUserRolesCommand(userId, req.Roles, req.RestaurantId), ct);
            return result.IsSuccess ? Results.NoContent() : Results.Problem(result.Error, statusCode: 400);
        }).RequireAuthorization(RoleName.PlatformAdministrator);

        group.MapPost("/users/{userId:guid}/deactivate", async (
            Guid userId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new DeactivateUserCommand(userId), ct);
            return result.IsSuccess ? Results.NoContent() : Results.Problem(result.Error, statusCode: 400);
        }).RequireAuthorization(RoleName.PlatformAdministrator);

        group.MapGet("/permissions", async (ISender sender, CancellationToken ct) =>
        {
            var matrix = await sender.Send(new GetPermissionMatrixQuery(), ct);
            return Results.Ok(matrix);
        }).RequireAuthorization();

        return app;
    }

    private sealed record RegisterRequest(string Email, string Password);
    private sealed record LoginRequest(string Email, string Password);
    private sealed record LogoutRequest(string Token);
    private sealed record CreateUserRequest(string Email, string Password, IReadOnlyList<string> Roles, Guid? RestaurantId);
    private sealed record ChangeRolesRequest(IReadOnlyList<string> Roles, Guid? RestaurantId);
}
