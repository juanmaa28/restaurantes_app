using FluentValidation;
using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.BuildingBlocks.Application.Behaviors;
using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.BuildingBlocks.Infrastructure.Authentication;
using RestaurantesApp.BuildingBlocks.Infrastructure.HealthChecks;
using RestaurantesApp.BuildingBlocks.Infrastructure.Messaging;
using RestaurantesApp.Delivery.Api;
using RestaurantesApp.Delivery.Infrastructure;
using RestaurantesApp.Ordering.Application.IntegrationEvents;
using Serilog;

Environment.SetEnvironmentVariable("SERVICE_NAME", "delivery");

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

builder.Services.AddProblemDetails();
builder.Services.AddRestaurantesHealthChecks();

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IIdGenerator, GuidIdGenerator>();
builder.Services.AddScoped<IUnitOfWork, NoOpUnitOfWork>();
builder.Services.AddSingleton<ICurrentUserService, AnonymousCurrentUserService>();

builder.Services.AddRabbitMqEventBus(builder.Configuration);
builder.Services
    .SubscribeToIntegrationEvent<OrderReadyForPickupIntegrationEvent>()
    .SubscribeToIntegrationEvent<OrderCancelledIntegrationEvent>();

builder.Services.AddRemoteBearerAuthentication(builder.Configuration);

builder.Services.AddDeliveryInfrastructure();

builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("Courier", p => p.RequireRole("Courier"));
    opts.AddPolicy("PlatformAdministrator", p => p.RequireRole("PlatformAdministrator"));
    opts.AddPolicy("AnyAuthenticated", p => p.RequireAuthenticatedUser());
});

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(RestaurantesApp.Delivery.Application.Couriers.Commands.RegisterCourierCommand).Assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
    cfg.AddOpenBehavior(typeof(UnitOfWorkBehavior<,>));
});

builder.Services.AddValidatorsFromAssembly(
    typeof(RestaurantesApp.Delivery.Application.Couriers.Commands.RegisterCourierCommand).Assembly);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapDeliveryEndpoints();
app.MapRestaurantesHealthChecks();

app.Run();
