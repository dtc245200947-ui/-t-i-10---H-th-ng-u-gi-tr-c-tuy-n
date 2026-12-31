using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName")
    ?? "localhost";
var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue, durable: true,
    exclusive: false, autoDelete: false, arguments: null);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, eventArgs) =>
{
    TaskMessage? task;
    try
    {
        var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
        task = JsonSerializer.Deserialize<TaskMessage>(json);
    }
    catch (JsonException)
    {
        task = null;
    }
    if (task is null)
    {
        await channel.BasicNackAsync(eventArgs.DeliveryTag,
            multiple: false, requeue: false);
        return;
    }
    Console.WriteLine($"Dang xu ly {task.TaskId}: {task.TaskName}");
    await Task.Delay(TimeSpan.FromSeconds(2));
    await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
    Console.WriteLine($"Hoan tat {task.TaskId}");
};
await channel.BasicConsumeAsync(
    queue: QueueNames.TaskQueue, autoAck: false, consumer: consumer);
Console.WriteLine("TaskProcessor dang lang nghe. Ctrl+C de dung.");
await Task.Delay(Timeout.InfiniteTimeSpan);
