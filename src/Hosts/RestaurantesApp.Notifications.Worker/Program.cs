using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.BuildingBlocks.Infrastructure.Messaging;
using RestaurantesApp.Delivery.Application.IntegrationEvents;
using RestaurantesApp.Notifications.Infrastructure;
using RestaurantesApp.Ordering.Application.IntegrationEvents;
using RestaurantesApp.Payments.Application.IntegrationEvents;
using Serilog;

Environment.SetEnvironmentVariable("SERVICE_NAME", "notifications");

var builder = Host.CreateApplicationBuilder(args);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateLogger();
builder.Logging.ClearProviders();
builder.Logging.AddSerilog();

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IIdGenerator, GuidIdGenerator>();

builder.Services.AddRabbitMqEventBus(builder.Configuration);
builder.Services
    .SubscribeToIntegrationEvent<OrderPlacedIntegrationEvent>()
    .SubscribeToIntegrationEvent<PaymentApprovedIntegrationEvent>()
    .SubscribeToIntegrationEvent<DeliveryCompletedIntegrationEvent>();

builder.Services.AddNotificationsInfrastructure();

var host = builder.Build();
await host.RunAsync();
