using EduSubmit.Contracts;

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
    var job = new GradingJobMessage(submissionId,
        request.AssignmentId, request.StudentId,
        request.AnswerText, DateTimeOffset.UtcNow);
    await publisher.PublishAsync(job, cancellationToken);
    var url = $"/api/submissions/{submissionId}";
    return Results.Accepted(url,
        new SubmissionAcceptedResponse(submissionId, "Processing", url));
});

app.MapGet("/api/submissions/{submissionId:int}", (
    int submissionId, SubmissionStore store) =>
{
    var status = store.GetStatus(submissionId);
    return status is null ? Results.NotFound() :
        Results.Ok(new SubmissionStatusResponse(submissionId, status));
});

app.Run();
