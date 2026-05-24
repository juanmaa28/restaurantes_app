using FluentValidation;
using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.BuildingBlocks.Application.Behaviors;
using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.Catalog.Api;
using RestaurantesApp.Catalog.Infrastructure;
using RestaurantesApp.Delivery.Api;
using RestaurantesApp.Delivery.Infrastructure;
using RestaurantesApp.Identity.Api;
using RestaurantesApp.Identity.Infrastructure;
using RestaurantesApp.Ordering.Api;
using RestaurantesApp.Ordering.Infrastructure;
using RestaurantesApp.Payments.Api;
using RestaurantesApp.Payments.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();

// Shared infrastructure (stub implementations, overridden by Identity below)
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IIdGenerator, GuidIdGenerator>();
builder.Services.AddSingleton<IIntegrationEventBus, InMemoryIntegrationEventBus>();
builder.Services.AddScoped<IUnitOfWork, NoOpUnitOfWork>();

// Context infrastructure (Identity overrides ICurrentUserService with real impl)
builder.Services.AddCatalogInfrastructure();
builder.Services.AddOrderingInfrastructure();
builder.Services.AddPaymentsInfrastructure();
builder.Services.AddDeliveryInfrastructure();
builder.Services.AddIdentityInfrastructure();

// Authorization policies — one per role
builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("Customer", p => p.RequireRole("Customer"));
    opts.AddPolicy("RestaurantManager", p => p.RequireRole("RestaurantManager"));
    opts.AddPolicy("RestaurantStaff", p => p.RequireRole("RestaurantStaff", "RestaurantManager"));
    opts.AddPolicy("Courier", p => p.RequireRole("Courier"));
    opts.AddPolicy("PlatformAdministrator", p => p.RequireRole("PlatformAdministrator"));
    opts.AddPolicy("RestaurantPersonnel", p => p.RequireRole("RestaurantManager", "RestaurantStaff", "PlatformAdministrator"));
    opts.AddPolicy("AnyAuthenticated", p => p.RequireAuthenticatedUser());
});

// MediatR — scan all application assemblies
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblies(
        typeof(RestaurantesApp.Catalog.Application.Commands.CreateRestaurantCommand).Assembly,
        typeof(RestaurantesApp.Ordering.Application.Commands.PlaceOrderCommand).Assembly,
        typeof(RestaurantesApp.Payments.Application.Commands.CreatePaymentCommand).Assembly,
        typeof(RestaurantesApp.Delivery.Application.Couriers.Commands.RegisterCourierCommand).Assembly,
        typeof(RestaurantesApp.Identity.Application.Users.Commands.RegisterCustomerCommand).Assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
    cfg.AddOpenBehavior(typeof(UnitOfWorkBehavior<,>));
});

// FluentValidation
builder.Services.AddValidatorsFromAssemblies([
    typeof(RestaurantesApp.Catalog.Application.Commands.CreateRestaurantCommand).Assembly,
    typeof(RestaurantesApp.Ordering.Application.Commands.PlaceOrderCommand).Assembly,
    typeof(RestaurantesApp.Payments.Application.Commands.CreatePaymentCommand).Assembly,
    typeof(RestaurantesApp.Delivery.Application.Couriers.Commands.RegisterCourierCommand).Assembly,
    typeof(RestaurantesApp.Identity.Application.Users.Commands.RegisterCustomerCommand).Assembly
]);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

// Endpoints
app.MapCatalogEndpoints();
app.MapOrderingEndpoints();
app.MapPaymentsEndpoints();
app.MapDeliveryEndpoints();
app.MapIdentityEndpoints();

// Seed development users
if (app.Environment.IsDevelopment())
    await SeedDevelopmentData(app);

app.Run();

static async Task SeedDevelopmentData(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var sender = scope.ServiceProvider.GetRequiredService<ISender>();

    await sender.Send(new RestaurantesApp.Identity.Application.Users.Commands.CreateUserCommand(
        "admin@local", "admin123",
        [RestaurantesApp.Identity.Domain.ValueObjects.RoleName.PlatformAdministrator], null));

    await sender.Send(new RestaurantesApp.Identity.Application.Users.Commands.RegisterCustomerCommand(
        "alice@local", "alice123"));

    await sender.Send(new RestaurantesApp.Identity.Application.Users.Commands.RegisterCustomerCommand(
        "bob@local", "bob123"));

    var courierResult1 = await sender.Send(
        new RestaurantesApp.Identity.Application.Users.Commands.CreateUserCommand(
            "courier1@local", "courier1pw",
            [RestaurantesApp.Identity.Domain.ValueObjects.RoleName.Courier], null));
    _ = courierResult1;

    var courierResult2 = await sender.Send(
        new RestaurantesApp.Identity.Application.Users.Commands.CreateUserCommand(
            "courier2@local", "courier2pw",
            [RestaurantesApp.Identity.Domain.ValueObjects.RoleName.Courier], null));
    _ = courierResult2;
}

public partial class Program { }
