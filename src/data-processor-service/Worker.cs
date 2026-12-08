using System.Text;
using System.Text.Json;
using DataProcessor.Model;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace DataProcessor;

/// <summary>
/// Background service that consumes Claim-Check notifications from RabbitMQ
/// 
/// Resolves each one against the raw-db MongoDB, and (for now) logs what it received
/// Processes one message at a time. Manual ack only after successful handling so a crash re-queues the message.
/// </summary>
public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly RawDocumentStore _rawStore;
    private readonly IServiceScopeFactory _scopeFactory;

    private IConnection? _connection;
    private IChannel? _channel;

    public Worker(ILogger<Worker> logger, IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _rawStore = new RawDocumentStore();
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        bool isDocker = File.Exists("/.dockerenv")
            || Environment.GetEnvironmentVariable("RUNNING_IN_DOCKER") == "true";

        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? (isDocker ? "rabbitmq" : "localhost"),
            Port     = int.Parse(Environment.GetEnvironmentVariable("RABBITMQ_PORT") ?? "5672"),
            UserName = Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "guest",
            Password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest",
        };

        string queue = Environment.GetEnvironmentVariable("RABBITMQ_QUEUE") ?? "data_processing_queue";

        _connection = await factory.CreateConnectionAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

        // Declare the queue durable to match the scraper's declaration.
        await _channel.QueueDeclareAsync(
            queue: queue, durable: true, exclusive: false, autoDelete: false,
            arguments: null, cancellationToken: stoppingToken);

        // One message at a time. Doesn't dispatch a new one until the current is acked.
        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false,
            cancellationToken: stoppingToken);

        _logger.LogInformation("Listening on queue '{Queue}'...", queue);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            if (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Cancellation requested, skipping message.");
                return;
            }

            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                var msg = JsonSerializer.Deserialize<ClaimCheckMessage>(json);

                if (msg is null || string.IsNullOrWhiteSpace(msg.DocumentId))
                {
                    _logger.LogWarning("Received malformed message, discarding: {Json}", json);
                    await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                    return;
                }

                var doc = await _rawStore.GetByIdAsync(msg.DocumentId, stoppingToken);

                if (doc is null)
                {
                    _logger.LogWarning("No Mongo document for id '{Id}' (source={Source}, entity={Entity})",
                        msg.DocumentId, msg.Source, msg.EntityType);
                }
                else
                {
                    using var scope = _scopeFactory.CreateScope();
                    var processor = scope.ServiceProvider.GetRequiredService<Processing.ClaimCheckProcessor>();

                    int affectedRows = await processor.ProcessAsync(msg.Source, msg.EntityType, doc, stoppingToken);

                    // Log the number of affected rows in the dimension tables for visibility.
                    _logger.LogInformation(
                        "Processed {Source}/{Entity} id={Id} ({affectedRows} dim rows affected).",
                        msg.Source, msg.EntityType, msg.DocumentId, affectedRows);
                }

                await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false);
            }
            catch(Exception ex) when (ex is OperationCanceledException or AlreadyClosedException && stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Cancellation requested, skipping message.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process message; re-queueing.");
                try
                {
                    await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                }
                catch (Exception nackEx)
                {
                    _logger.LogWarning(nackEx, "Could not nack message, it will redeliver on reconnect.");
                }   
            }
        };

        await _channel.BasicConsumeAsync(queue: queue, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);

        // Keep the service alive until shutdown.
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null) await _channel.CloseAsync(cancellationToken);
        if (_connection is not null) await _connection.CloseAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }
}
