using FluentValidation;
using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.BuildingBlocks.Application.Behaviors;
using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.BuildingBlocks.Infrastructure.Authentication;
using RestaurantesApp.BuildingBlocks.Infrastructure.HealthChecks;
using RestaurantesApp.BuildingBlocks.Infrastructure.Messaging;
using RestaurantesApp.Catalog.Api;
using RestaurantesApp.Catalog.Infrastructure;
using Serilog;

Environment.SetEnvironmentVariable("SERVICE_NAME", "catalog");

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

builder.Services.AddProblemDetails();
builder.Services.AddRestaurantesHealthChecks();

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IIdGenerator, GuidIdGenerator>();
builder.Services.AddScoped<IUnitOfWork, NoOpUnitOfWork>();
builder.Services.AddSingleton<ICurrentUserService, AnonymousCurrentUserService>();

builder.Services.AddRabbitMqEventBus(builder.Configuration);
builder.Services.AddRemoteBearerAuthentication(builder.Configuration);

builder.Services.AddCatalogInfrastructure();

builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("PlatformAdministrator", p => p.RequireRole("PlatformAdministrator"));
    opts.AddPolicy("RestaurantPersonnel", p => p.RequireRole("RestaurantManager", "RestaurantStaff", "PlatformAdministrator"));
});

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(RestaurantesApp.Catalog.Application.Commands.CreateRestaurantCommand).Assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
    cfg.AddOpenBehavior(typeof(UnitOfWorkBehavior<,>));
});

builder.Services.AddValidatorsFromAssembly(
    typeof(RestaurantesApp.Catalog.Application.Commands.CreateRestaurantCommand).Assembly);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapCatalogEndpoints();
app.MapRestaurantesHealthChecks();

app.Run();
