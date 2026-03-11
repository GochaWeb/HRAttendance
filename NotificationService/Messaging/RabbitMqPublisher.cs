using RabbitMQ.Client;
using System.Text;

namespace NotificationService.Messaging;

// ─────────────────────────────────────────
// RabbitMQ Publisher — sends notification messages
// to a RabbitMQ queue called "notifications"
//
// WHY RabbitMQ here and not Kafka directly?
// Kafka = high-throughput event log. Great for
//   service-to-service event streaming.
// RabbitMQ = task queue with acknowledgement.
//   Better for "deliver this notification exactly once
//   to a worker that sends an email/push/SMS".
//
// This class is the BRIDGE:
//   Kafka event → RabbitMQ queue → notification worker
//
// WHY IDisposable?
// RabbitMQ connections hold TCP sockets. We must
// close them properly or we leak OS resources.
// ─────────────────────────────────────────
public class RabbitMqPublisher : IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ILogger<RabbitMqPublisher> _logger;

    private const string QueueName = "notifications";

    public RabbitMqPublisher(IConfiguration configuration, ILogger<RabbitMqPublisher> logger)
    {
        _logger = logger;

        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:Host"] ?? "localhost",
            Port     = int.Parse(configuration["RabbitMQ:Port"] ?? "5672"),
            UserName = configuration["RabbitMQ:Username"] ?? "guest",
            Password = configuration["RabbitMQ:Password"] ?? "guest"
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        // ─────────────────────────────────────────
        // Declare the queue — idempotent operation.
        // If the queue already exists with the same settings → no error.
        // durable: true   → queue survives RabbitMQ restart
        // exclusive: false → other consumers can also connect
        // autoDelete: false → queue stays even when no consumers
        // ─────────────────────────────────────────
        _channel.QueueDeclare(
            queue:      QueueName,
            durable:    true,
            exclusive:  false,
            autoDelete: false,
            arguments:  null);
    }

    public void Publish(string message)
    {
        var body = Encoding.UTF8.GetBytes(message);

        // ─────────────────────────────────────────
        // BasicProperties.Persistent = true
        // → Message is written to disk by RabbitMQ
        //   so it survives a broker restart.
        // Without this: if RabbitMQ crashes, your
        //   notification is lost forever.
        // ─────────────────────────────────────────
        var properties = _channel.CreateBasicProperties();
        properties.Persistent = true;

        _channel.BasicPublish(
            exchange:   string.Empty,   // default exchange — routes by queue name
            routingKey: QueueName,
            basicProperties: properties,
            body: body);

        _logger.LogInformation(
            "Published notification to RabbitMQ queue '{Queue}'", QueueName);
    }

    public void Dispose()
    {
        _channel.Close();
        _connection.Close();
    }
}
