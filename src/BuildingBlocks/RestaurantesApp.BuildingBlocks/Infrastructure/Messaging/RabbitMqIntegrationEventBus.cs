using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.BuildingBlocks.Infrastructure.Messaging;

public sealed class RabbitMqIntegrationEventBus : IIntegrationEventBus
{
    private readonly RabbitMqConnection _connection;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqIntegrationEventBus> _logger;

    public RabbitMqIntegrationEventBus(
        RabbitMqConnection connection,
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqIntegrationEventBus> logger)
    {
        _connection = connection;
        _options = options.Value;
        _logger = logger;
    }

    public async Task PublishAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        var conn = await _connection.GetConnectionAsync(cancellationToken);
        await using var channel = await conn.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: _options.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            cancellationToken: cancellationToken);

        var eventName = integrationEvent.GetType().Name;
        var routingKey = ToRoutingKey(eventName);
        var json = JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType());
        var body = Encoding.UTF8.GetBytes(json);

        var props = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            Type = eventName,
            MessageId = integrationEvent.EventId.ToString(),
        };

        await channel.BasicPublishAsync(
            exchange: _options.ExchangeName,
            routingKey: routingKey,
            mandatory: false,
            basicProperties: props,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogInformation("Published integration event {EventName} ({EventId}) to {Exchange}/{RoutingKey}",
            eventName, integrationEvent.EventId, _options.ExchangeName, routingKey);
    }

    internal static string ToRoutingKey(string eventName)
    {
        var trimmed = eventName.EndsWith("IntegrationEvent") ? eventName[..^"IntegrationEvent".Length]
                    : eventName.EndsWith("Event") ? eventName[..^"Event".Length]
                    : eventName;
        var sb = new StringBuilder();
        for (var i = 0; i < trimmed.Length; i++)
        {
            var c = trimmed[i];
            if (char.IsUpper(c) && i > 0) sb.Append('.');
            sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }
}
