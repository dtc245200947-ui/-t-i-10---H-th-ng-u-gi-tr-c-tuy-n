using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SubmissionStore>();
builder.Services.AddSingleton<RabbitMqPublisher>();
var app = builder.Build();

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    SubmissionStore store,
    RabbitMqPublisher publisher,
    CancellationToken cancellationToken) =>
{
    var submissionId = store.CreateProcessingSubmission();
    var job = new GradingJobMessage(
        submissionId, request.AssignmentId, request.StudentId,
        request.AnswerText, DateTimeOffset.UtcNow);
    await publisher.PublishAsync(job, cancellationToken);
    return Results.Accepted($"/api/submissions/{submissionId}",
        new SubmissionAcceptedResponse(submissionId, "Processing",
            $"/api/submissions/{submissionId}"));
});

app.MapGet("/api/submissions/{submissionId:int}", (
    int submissionId, SubmissionStore store) =>
{
    var status = store.GetStatus(submissionId);
    return status is null
        ? Results.NotFound()
        : Results.Ok(new SubmissionStatusResponse(submissionId, status));
});

app.Run();

public sealed class SubmissionStore
{
    private int _nextSubmissionId = 1000;
    private readonly ConcurrentDictionary<int, string> _statuses = new();

    public int CreateProcessingSubmission()
    {
        var submissionId = Interlocked.Increment(ref _nextSubmissionId);
        _statuses[submissionId] = "Processing";
        return submissionId;
    }

    public string? GetStatus(int submissionId) =>
        _statuses.GetValueOrDefault(submissionId);
}

public sealed class RabbitMqPublisher(IConfiguration configuration)
{
    private readonly string _hostName =
        configuration["RabbitMq:HostName"] ?? "localhost";

    public async Task PublishAsync(
        GradingJobMessage job, CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory { HostName = _hostName };
        await using var connection =
            await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(
            queue: MessagingNames.GradingQueue,
            durable: true, exclusive: false, autoDelete: false,
            arguments: null, cancellationToken: cancellationToken);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job));
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture),
            Persistent = true
        };
        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: MessagingNames.GradingQueue,
            mandatory: false, basicProperties: properties,
            body: body, cancellationToken: cancellationToken);
    }
}
