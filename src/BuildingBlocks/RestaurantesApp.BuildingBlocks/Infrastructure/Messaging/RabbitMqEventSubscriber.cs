using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RestaurantesApp.BuildingBlocks.Application;

namespace RestaurantesApp.BuildingBlocks.Infrastructure.Messaging;

public sealed class RabbitMqEventSubscriber : BackgroundService
{
    private readonly RabbitMqConnection _connection;
    private readonly RabbitMqOptions _options;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RabbitMqEventSubscriber> _logger;
    private readonly IReadOnlyList<EventSubscription> _subscriptions;
    private IChannel? _channel;

    public RabbitMqEventSubscriber(
        RabbitMqConnection connection,
        IOptions<RabbitMqOptions> options,
        IServiceScopeFactory scopeFactory,
        IEnumerable<EventSubscription> subscriptions,
        ILogger<RabbitMqEventSubscriber> logger)
    {
        _connection = connection;
        _options = options.Value;
        _scopeFactory = scopeFactory;
        _subscriptions = subscriptions.ToList();
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_subscriptions.Count == 0)
        {
            _logger.LogInformation("No event subscriptions registered. Subscriber idle.");
            return;
        }

        // Retry connection — RabbitMQ might not be ready yet
        var attempt = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await StartConsumingAsync(stoppingToken);
                break;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                attempt++;
                var delay = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, attempt)));
                _logger.LogWarning(ex, "RabbitMQ subscriber failed to start (attempt {Attempt}). Retrying in {Delay}s",
                    attempt, delay.TotalSeconds);
                await Task.Delay(delay, stoppingToken);
            }
        }
    }

    private async Task StartConsumingAsync(CancellationToken cancellationToken)
    {
        var conn = await _connection.GetConnectionAsync(cancellationToken);
        _channel = await conn.CreateChannelAsync(cancellationToken: cancellationToken);

        await _channel.ExchangeDeclareAsync(
            exchange: _options.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            cancellationToken: cancellationToken);

        // Group subscriptions by queue (per-service queue)
        var queueName = $"{_options.QueuePrefix}.{Environment.GetEnvironmentVariable("SERVICE_NAME") ?? "unknown"}";

        await _channel.QueueDeclareAsync(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        foreach (var sub in _subscriptions)
        {
            var routingKey = RabbitMqIntegrationEventBus.ToRoutingKey(sub.EventType.Name);
            await _channel.QueueBindAsync(
                queue: queueName,
                exchange: _options.ExchangeName,
                routingKey: routingKey,
                cancellationToken: cancellationToken);
            _logger.LogInformation("Bound queue {Queue} to {Exchange}/{RoutingKey} for event {Event}",
                queueName, _options.ExchangeName, routingKey, sub.EventType.Name);
        }

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var typeName = ea.BasicProperties.Type;
                var sub = _subscriptions.FirstOrDefault(s => s.EventType.Name == typeName);
                if (sub is null)
                {
                    await _channel.BasicAckAsync(ea.DeliveryTag, false);
                    return;
                }

                var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                var evt = (IIntegrationEvent?)JsonSerializer.Deserialize(json, sub.EventType);
                if (evt is null)
                {
                    await _channel.BasicAckAsync(ea.DeliveryTag, false);
                    return;
                }

                using var scope = _scopeFactory.CreateScope();
                var handlerType = typeof(IIntegrationEventHandler<>).MakeGenericType(sub.EventType);
                var handlers = (IEnumerable<object>)scope.ServiceProvider
                    .GetRequiredService(typeof(IEnumerable<>).MakeGenericType(handlerType));

                var method = handlerType.GetMethod("HandleAsync")!;
                foreach (var handler in handlers)
                    await (Task)method.Invoke(handler, [evt, cancellationToken])!;

                await _channel.BasicAckAsync(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to handle event. Requeuing.");
                await _channel.BasicNackAsync(ea.DeliveryTag, false, true);
            }
        };

        await _channel.BasicConsumeAsync(queueName, autoAck: false, consumer: consumer, cancellationToken: cancellationToken);

        // Block until cancelled
        await Task.Delay(Timeout.Infinite, cancellationToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null)
        {
            await _channel.CloseAsync(cancellationToken);
            _channel.Dispose();
        }
        await base.StopAsync(cancellationToken);
    }
}

public sealed record EventSubscription(Type EventType);
