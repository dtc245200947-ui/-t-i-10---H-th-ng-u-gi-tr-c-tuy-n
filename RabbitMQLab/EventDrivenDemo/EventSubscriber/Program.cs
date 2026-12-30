using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

if (args.Length == 0)
{
    Console.WriteLine("Cu phap: dotnet run --project EventSubscriber -- \"order.*\"");
    return;
}

var bindingPattern = args[0];
var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var portText = Environment.GetEnvironmentVariable("RabbitMQ__Port");
var port = int.TryParse(portText, out var configuredPort) ? configuredPort : 5672;
var userName = Environment.GetEnvironmentVariable("RabbitMQ__UserName") ?? "guest";
var password = Environment.GetEnvironmentVariable("RabbitMQ__Password") ?? "guest";

var factory = new ConnectionFactory
{
    HostName = hostName,
    Port = port,
    UserName = userName,
    Password = password
};

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventRouting.ExchangeName,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false,
    arguments: null);

var safePattern = bindingPattern.Replace("*", "star").Replace("#", "hash").Replace(".", "_");
var subscriberId = Environment.GetEnvironmentVariable("SUBSCRIBER_ID")
    ?? $"{safePattern}-{Guid.NewGuid():N}";
var queueName = $"eventdriven.{subscriberId}";

await channel.QueueDeclareAsync(
    queue: queueName,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

await channel.QueueBindAsync(
    queue: queueName,
    exchange: EventRouting.ExchangeName,
    routingKey: bindingPattern,
    arguments: null);

var processedIds = new ConcurrentDictionary<string, byte>();
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, eventArgs) =>
{
    var routingKey = eventArgs.RoutingKey;
    var json = Encoding.UTF8.GetString(eventArgs.Body.Span);

    try
    {
        var envelope = JsonSerializer.Deserialize<EventEnvelope>(json);
        if (envelope is null)
        {
            await channel.BasicNackAsync(eventArgs.DeliveryTag, false, false);
            Console.WriteLine($"[LOI] JSON hop le routingKey={routingKey}");
            return;
        }

        if (!processedIds.TryAdd(envelope.EventId, 0))
        {
            Console.WriteLine(
                $"[TRUNG LAP] routingKey={routingKey}, EventId={envelope.EventId}, BO QUA");
            await channel.BasicAckAsync(eventArgs.DeliveryTag, false);
            return;
        }

        Console.WriteLine(
            $"[NHAN] pattern={bindingPattern}, routingKey={routingKey}, " +
            $"EventId={envelope.EventId}, payload={envelope.Payload}");
        await channel.BasicAckAsync(eventArgs.DeliveryTag, false);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[LOI] routingKey={routingKey}, {ex.Message}");
        await channel.BasicNackAsync(eventArgs.DeliveryTag, false, true);
    }
};

await channel.BasicConsumeAsync(
    queue: queueName,
    autoAck: false,
    consumer: consumer);

Console.WriteLine($"Subscriber da ket noi RabbitMQ: {hostName}:{port}");
Console.WriteLine($"Queue: {queueName}");
Console.WriteLine($"Binding pattern: {bindingPattern}");
Console.WriteLine("Dang lang nghe. Ctrl+C de dung.");
await Task.Delay(Timeout.InfiniteTimeSpan);
