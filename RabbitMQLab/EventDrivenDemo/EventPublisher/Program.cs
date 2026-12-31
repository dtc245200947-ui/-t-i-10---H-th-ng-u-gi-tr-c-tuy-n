using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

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

Console.WriteLine($"Publisher da ket noi RabbitMQ: {hostName}:{port}");
Console.WriteLine($"Exchange: {EventRouting.ExchangeName} (topic)");

var lastEnvelope = (EventEnvelope?)null;
while (true)
{
    Console.WriteLine();
    Console.WriteLine("1. Phat order.created");
    Console.WriteLine("2. Phat user.registered");
    Console.WriteLine("3. Phat order.payment.completed (routing key 3 phan)");
    Console.WriteLine("4. Nhap routing key va payload tuy chinh");
    Console.WriteLine("5. Phat lai su kien gan nhat (same EventId)");
    Console.WriteLine("0. Thoat");
    Console.Write("Lua chon: ");

    var choice = Console.ReadLine()?.Trim();
    EventEnvelope? envelope;
    string routingKey;

    if (choice == "0")
    {
        break;
    }

    if (choice == "1")
    {
        routingKey = "order.created";
        envelope = CreateEnvelope(routingKey, "orderId=1001; amount=250000");
    }
    else if (choice == "2")
    {
        routingKey = "user.registered";
        envelope = CreateEnvelope(routingKey, "userId=42; email=user42@example.com");
    }
    else if (choice == "3")
    {
        routingKey = "order.payment.completed";
        envelope = CreateEnvelope(routingKey, "orderId=1002; paymentStatus=completed");
    }
    else if (choice == "4")
    {
        Console.Write("Routing key: ");
        routingKey = Console.ReadLine()?.Trim() ?? "";
        Console.Write("Payload: ");
        var payload = Console.ReadLine() ?? "";

        if (string.IsNullOrWhiteSpace(routingKey))
        {
            Console.WriteLine("Routing key khong duoc rong.");
            continue;
        }

        envelope = CreateEnvelope(routingKey, payload);
    }
    else if (choice == "5")
    {
        if (lastEnvelope is null)
        {
            Console.WriteLine("Chua co su kien de phat lai.");
            continue;
        }
        envelope = lastEnvelope;
        routingKey = envelope.EventType;
    }
    else
    {
        Console.WriteLine("Lua chon khong hop le.");
        continue;
    }

    var json = JsonSerializer.SerializeToUtf8Bytes(envelope);
    var properties = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = envelope.EventId,
        DeliveryMode = DeliveryModes.Persistent
    };

    await channel.BasicPublishAsync(
        exchange: EventRouting.ExchangeName,
        routingKey: routingKey,
        mandatory: false,
        basicProperties: properties,
        body: json);

    lastEnvelope = envelope;
    Console.WriteLine(
        $"DA GUI routingKey={routingKey}, EventId={envelope.EventId}, payload={envelope.Payload}");
}

static EventEnvelope CreateEnvelope(string eventType, string payload)
{
    return new EventEnvelope(
        Guid.NewGuid().ToString("N"),
        eventType,
        payload,
        DateTimeOffset.UtcNow);
}
