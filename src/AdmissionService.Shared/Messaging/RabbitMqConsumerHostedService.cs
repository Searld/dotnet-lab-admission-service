using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace AdmissionService.Shared.Messaging;

public abstract class RabbitMqConsumerHostedService : BackgroundService, IDisposable
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger _logger;
    private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private IConnection? _connection;
    private IModel? _channel;

    protected RabbitMqConsumerHostedService(IOptions<RabbitMqOptions> options, ILogger logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    protected abstract string QueueName { get; }
    protected abstract IEnumerable<string> RoutingKeys { get; }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            DispatchConsumersAsync = true
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(_options.ExchangeName, ExchangeType.Topic, durable: true);
        _channel.QueueDeclare(QueueName, durable: true, exclusive: false, autoDelete: false);

        foreach (var routingKey in RoutingKeys)
        {
            _channel.QueueBind(QueueName, _options.ExchangeName, routingKey);
        }

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, args) =>
        {
            try
            {
                var body = Encoding.UTF8.GetString(args.Body.ToArray());
                await HandleMessageAsync(args.RoutingKey, body, stoppingToken);
                _channel.BasicAck(args.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process message with routing key {RoutingKey}", args.RoutingKey);
                _channel.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
            }
        };

        _channel.BasicConsume(QueueName, autoAck: false, consumer);
        _logger.LogInformation("RabbitMQ consumer {Queue} started", QueueName);
        return Task.CompletedTask;
    }

    protected abstract Task HandleMessageAsync(string routingKey, string body, CancellationToken cancellationToken);

    protected T Deserialize<T>(string body) =>
        JsonSerializer.Deserialize<T>(body, _jsonOptions)
        ?? throw new InvalidOperationException($"Cannot deserialize message to {typeof(T).Name}");

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
