using System.Text;
using System.Text.Json;
using Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Infrastructure.Messaging;

public class RabbitMQMessagePublisher : IMessagePublisher
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ILogger<RabbitMQMessagePublisher> _logger;
    private readonly string _exchangeName;

    public RabbitMQMessagePublisher(IConnection connection, ILogger<RabbitMQMessagePublisher> logger, string exchangeName = "agentic-ecommerce")
    {
        _connection = connection;
        _logger = logger;
        _exchangeName = exchangeName;
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(exchangeName, ExchangeType.Topic, durable: true);
    }

    public async Task PublishAsync<T>(T message, CancellationToken cancellationToken) where T : class
    {
        try
        {
            var routingKey = typeof(T).Name.ToLower();
            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            var properties = _channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.ContentType = "application/json";
            properties.Type = typeof(T).Name;

            _channel.BasicPublish(
                exchange: _exchangeName,
                routingKey: routingKey,
                basicProperties: properties,
                body: body);

            _logger.LogInformation("Published message {MessageType} with routing key {RoutingKey}", typeof(T).Name, routingKey);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error publishing message {MessageType}", typeof(T).Name);
            throw;
        }
    }
}
