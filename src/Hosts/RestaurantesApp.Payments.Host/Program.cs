using FluentValidation;
using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.BuildingBlocks.Application.Behaviors;
using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.BuildingBlocks.Infrastructure.Authentication;
using RestaurantesApp.BuildingBlocks.Infrastructure.HealthChecks;
using RestaurantesApp.BuildingBlocks.Infrastructure.Messaging;
using RestaurantesApp.Delivery.Application.IntegrationEvents;
using RestaurantesApp.Ordering.Application.IntegrationEvents;
using RestaurantesApp.Payments.Api;
using RestaurantesApp.Payments.Infrastructure;
using Serilog;

Environment.SetEnvironmentVariable("SERVICE_NAME", "payments");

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
    .SubscribeToIntegrationEvent<OrderPlacedIntegrationEvent>()
    .SubscribeToIntegrationEvent<DeliveryCompletedIntegrationEvent>();

builder.Services.AddRemoteBearerAuthentication(builder.Configuration);

builder.Services.AddPaymentsInfrastructure();

builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("RestaurantManager", p => p.RequireRole("RestaurantManager", "PlatformAdministrator"));
    opts.AddPolicy("PlatformAdministrator", p => p.RequireRole("PlatformAdministrator"));
    opts.AddPolicy("AnyAuthenticated", p => p.RequireAuthenticatedUser());
});

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(RestaurantesApp.Payments.Application.Commands.CreatePaymentCommand).Assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
    cfg.AddOpenBehavior(typeof(UnitOfWorkBehavior<,>));
});

builder.Services.AddValidatorsFromAssembly(
    typeof(RestaurantesApp.Payments.Application.Commands.CreatePaymentCommand).Assembly);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapPaymentsEndpoints();
app.MapRestaurantesHealthChecks();

app.Run();
