using EduSubmit.Grpc;
using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(_ =>
    GrpcChannel.ForAddress("http://localhost:5101"));
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(
        provider.GetRequiredService<GrpcChannel>()));

var app = builder.Build();

app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    GradingService.GradingServiceClient client) =>
{
    var submission = new StoredSubmission(
        1001, request.AssignmentId,
        request.StudentId, request.AnswerText);

    var reply = await client.GradeSubmissionAsync(
        new GradeSubmissionRequest
        {
            SubmissionId = submission.SubmissionId,
            AssignmentId = submission.AssignmentId,
            StudentId = submission.StudentId,
            AnswerText = submission.AnswerText
        });

    return Results.Ok(new SubmissionResult(
        reply.SubmissionId, reply.Score,
        reply.Feedback, reply.Grader));
});

app.Run();

public sealed record SubmitAssignmentRequest(
    int AssignmentId, string StudentId, string AnswerText);
public sealed record StoredSubmission(
    int SubmissionId, int AssignmentId,
    string StudentId, string AnswerText);
public sealed record SubmissionResult(
    int SubmissionId, int Score,
    string Feedback, string Grader);
