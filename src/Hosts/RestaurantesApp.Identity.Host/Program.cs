using FluentValidation;
using MediatR;
using RestaurantesApp.BuildingBlocks.Application;
using RestaurantesApp.BuildingBlocks.Application.Behaviors;
using RestaurantesApp.BuildingBlocks.Infrastructure;
using RestaurantesApp.BuildingBlocks.Infrastructure.HealthChecks;
using RestaurantesApp.BuildingBlocks.Infrastructure.Messaging;
using RestaurantesApp.Identity.Api;
using RestaurantesApp.Identity.Domain.ValueObjects;
using RestaurantesApp.Identity.Infrastructure;
using Serilog;

Environment.SetEnvironmentVariable("SERVICE_NAME", "identity");

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

builder.Services.AddProblemDetails();
builder.Services.AddRestaurantesHealthChecks();

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IIdGenerator, GuidIdGenerator>();
builder.Services.AddScoped<IUnitOfWork, NoOpUnitOfWork>();

builder.Services.AddRabbitMqEventBus(builder.Configuration);

// Identity uses LOCAL bearer auth handler (it owns the token store)
builder.Services.AddIdentityInfrastructure();

builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("PlatformAdministrator", p => p.RequireRole(RoleName.PlatformAdministrator));
    opts.AddPolicy("AnyAuthenticated", p => p.RequireAuthenticatedUser());
});

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(RestaurantesApp.Identity.Application.Users.Commands.RegisterCustomerCommand).Assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
    cfg.AddOpenBehavior(typeof(UnitOfWorkBehavior<,>));
});

builder.Services.AddValidatorsFromAssembly(
    typeof(RestaurantesApp.Identity.Application.Users.Commands.RegisterCustomerCommand).Assembly);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapIdentityEndpoints();
app.MapRestaurantesHealthChecks();

// Dev seed
if (app.Environment.IsDevelopment())
    await SeedDevelopmentData(app);

app.Run();

static async Task SeedDevelopmentData(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var sender = scope.ServiceProvider.GetRequiredService<MediatR.ISender>();

    await sender.Send(new RestaurantesApp.Identity.Application.Users.Commands.CreateUserCommand(
        "admin@local", "admin123",
        [RoleName.PlatformAdministrator], null));

    await sender.Send(new RestaurantesApp.Identity.Application.Users.Commands.RegisterCustomerCommand(
        "alice@local", "alice123"));

    await sender.Send(new RestaurantesApp.Identity.Application.Users.Commands.CreateUserCommand(
        "courier1@local", "courier1pw",
        [RoleName.Courier], null));
}
