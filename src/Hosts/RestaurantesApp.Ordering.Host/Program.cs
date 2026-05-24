using FluentValidation;
using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.BuildingBlocks.Application.Behaviors;
using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.BuildingBlocks.Infrastructure.Authentication;
using RestaurantesApp.BuildingBlocks.Infrastructure.HealthChecks;
using RestaurantesApp.BuildingBlocks.Infrastructure.Messaging;
using RestaurantesApp.Delivery.Application.IntegrationEvents;
using RestaurantesApp.Ordering.Api;
using RestaurantesApp.Ordering.Infrastructure;
using Serilog;

Environment.SetEnvironmentVariable("SERVICE_NAME", "ordering");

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
    .SubscribeToIntegrationEvent<DeliveryPickedUpIntegrationEvent>()
    .SubscribeToIntegrationEvent<DeliveryCompletedIntegrationEvent>();

builder.Services.AddRemoteBearerAuthentication(builder.Configuration);

builder.Services.AddOrderingInfrastructureStandalone(builder.Configuration);

builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("Customer", p => p.RequireRole("Customer"));
    opts.AddPolicy("RestaurantPersonnel", p => p.RequireRole("RestaurantManager", "RestaurantStaff", "PlatformAdministrator"));
    opts.AddPolicy("RestaurantManager", p => p.RequireRole("RestaurantManager", "PlatformAdministrator"));
    opts.AddPolicy("AnyAuthenticated", p => p.RequireAuthenticatedUser());
});

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(RestaurantesApp.Ordering.Application.Commands.PlaceOrderCommand).Assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
    cfg.AddOpenBehavior(typeof(UnitOfWorkBehavior<,>));
});

builder.Services.AddValidatorsFromAssembly(
    typeof(RestaurantesApp.Ordering.Application.Commands.PlaceOrderCommand).Assembly);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapOrderingEndpoints();
app.MapRestaurantesHealthChecks();

app.Run();
