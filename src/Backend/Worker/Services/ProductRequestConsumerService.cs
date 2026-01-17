using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Domain.Events;

namespace Worker.Services;

public class ProductRequestConsumerService : BackgroundService
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ILogger<ProductRequestConsumerService> _logger;
    private readonly string _queueName = "product-requests";

    public ProductRequestConsumerService(
        IConnection connection,
        ILogger<ProductRequestConsumerService> logger)
    {
        _connection = connection;
        _logger = logger;
        _channel = _connection.CreateModel();
        
        _channel.ExchangeDeclare("agentic-ecommerce", ExchangeType.Topic, durable: true);
        _channel.QueueDeclare(_queueName, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(_queueName, "agentic-ecommerce", "productrequestcreatedevent", null);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumer = new EventingBasicConsumer(_channel);
        
        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            
            try
            {
                var productRequestCreated = JsonSerializer.Deserialize<ProductRequestCreatedEvent>(message);
                
                if (productRequestCreated != null)
                {
                    _logger.LogInformation(
                        "Processing product request: {RequestId} for product {ProductId} from {UserEmail}",
                        productRequestCreated.RequestId,
                        productRequestCreated.ProductId,
                        productRequestCreated.UserEmail);
                    
                    // Here you can add additional processing logic
                    // For example: send notification, update status, etc.
                    
                    _channel.BasicAck(ea.DeliveryTag, false);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message: {Message}", message);
                _channel.BasicNack(ea.DeliveryTag, false, true);
            }
        };

        _channel.BasicConsume(_queueName, false, consumer);
        
        _logger.LogInformation("Product Request Consumer Service started. Waiting for messages...");

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    public override void Dispose()
    {
        _channel?.Close();
        _channel?.Dispose();
        _connection?.Close();
        _connection?.Dispose();
        base.Dispose();
    }
}
