using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Shared.Infrastructure.Messaging;

public interface IMessageConsumer
{
    void Subscribe<T>(string queueName, Action<T> handler) where T : class;
}

public class RabbitMQConsumer : IMessageConsumer
{
    private readonly IConnection _connection;
    private readonly IModel _channel;

    public RabbitMQConsumer(string hostName, string userName, string password)
    {
        var factory = new RabbitMQ.Client.ConnectionFactory
        {
            HostName = hostName,
            UserName = userName,
            Password = password
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
    }

    public void Subscribe<T>(string queueName, Action<T> handler) where T : class
    {
        _channel.QueueDeclare(queue: queueName, durable: true, exclusive: false, autoDelete: false);

        var consumer = new RabbitMQ.Client.Events.EventingBasicConsumer(_channel);
        consumer.Received += (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var json = System.Text.Encoding.UTF8.GetString(body);
            var message = System.Text.Json.JsonSerializer.Deserialize<T>(json);

            if (message != null)
                handler(message);
        };

        _channel.BasicConsume(queue: queueName, autoAck: true, consumer: consumer);
    }
}