using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var taskName = args.Length > 0 ? string.Join(" ", args) : "Tao bao cao";
var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName")
    ?? "localhost";
var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

var message = new TaskMessage(
    TaskId: Guid.NewGuid().ToString("N"),
    TaskName: taskName.Trim(),
    Priority: 1,
    CreatedAt: DateTimeOffset.UtcNow);

var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
var properties = new BasicProperties
{
    ContentType = "application/json",
    MessageId = message.TaskId,
    Persistent = true
};
await channel.BasicPublishAsync(
    exchange: string.Empty,
    routingKey: QueueNames.TaskQueue,
    mandatory: false,
    basicProperties: properties,
    body: body);
Console.WriteLine($"Da gui {message.TaskId}: {message.TaskName}");
