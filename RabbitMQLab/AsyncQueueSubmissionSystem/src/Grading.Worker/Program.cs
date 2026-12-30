using System.Globalization;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var rabbitMqHostName = Environment.GetEnvironmentVariable("RabbitMq__HostName")
    ?? "localhost";
var factory = new ConnectionFactory { HostName = rabbitMqHostName };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(
    queue: MessagingNames.GradingQueue,
    durable: true, exclusive: false, autoDelete: false, arguments: null);
await channel.ExchangeDeclareAsync(
    exchange: MessagingNames.SubmissionEventsExchange,
    type: ExchangeType.Topic,
    durable: true, autoDelete: false);
await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, eventArgs) =>
{
    GradingJobMessage? job;
    try
    {
        var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
        job = JsonSerializer.Deserialize<GradingJobMessage>(json);
    }
    catch (JsonException)
    {
        job = null;
    }
    if (job is null || job.AnswerText is null)
    {
        await channel.BasicNackAsync(eventArgs.DeliveryTag,
            multiple: false, requeue: false);
        return;
    }
    Console.WriteLine($"Nhan {job.SubmissionId}, " +
        $"redelivered={eventArgs.Redelivered}, pid={Environment.ProcessId}");
    var score = Grade(job.AnswerText);
    await Task.Delay(TimeSpan.FromSeconds(2));
    var gradedEvent = new SubmissionGradedEvent(
        job.SubmissionId,
        job.AssignmentId,
        job.StudentId,
        score,
        "Graded",
        DateTimeOffset.UtcNow);
    await PublishGradedEventAsync(channel, gradedEvent);
    Console.WriteLine($"Da cham submission {job.SubmissionId}: " +
        $"score={score}, student={job.StudentId}. Da goi publish SubmissionGraded.");
    await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(
    queue: MessagingNames.GradingQueue, autoAck: false, consumer: consumer);
Console.WriteLine("Grading.Worker dang lang nghe hang doi edusubmit.grading.jobs.");
Console.WriteLine("Nhan Ctrl+C de dung worker.");
await Task.Delay(Timeout.InfiniteTimeSpan);

static int Grade(string answerText)
{
    var normalized = answerText.Trim();
    return normalized.Length switch
    {
        >= 80 => 10,
        >= 40 => 8,
        >= 12 => 6,
        _ => 3
    };
}

static async Task PublishGradedEventAsync(
    IChannel channel,
    SubmissionGradedEvent gradedEvent)
{
    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(gradedEvent));
    var properties = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = gradedEvent.SubmissionId.ToString(CultureInfo.InvariantCulture),
        Type = nameof(SubmissionGradedEvent),
        Persistent = true
    };
    await channel.BasicPublishAsync(
        exchange: MessagingNames.SubmissionEventsExchange,
        routingKey: MessagingNames.SubmissionGradedRoutingKey,
        mandatory: false,
        basicProperties: properties,
        body: body);
}
