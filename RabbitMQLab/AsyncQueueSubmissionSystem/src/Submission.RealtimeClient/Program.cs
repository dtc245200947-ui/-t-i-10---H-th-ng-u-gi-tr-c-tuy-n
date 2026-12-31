using System.Net;
using System.Net.Http.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

var submissionApiUrl = args.Length > 0
    ? args[0].TrimEnd('/')
    : "http://localhost:5200";
var notificationApiUrl = args.Length > 1
    ? args[1].TrimEnd('/')
    : "http://localhost:5300";

using var submissionHttp = new HttpClient
{
    BaseAddress = new Uri(submissionApiUrl)
};
using var notificationHttp = new HttpClient
{
    BaseAddress = new Uri(notificationApiUrl)
};
await using var connection = new HubConnectionBuilder()
    .WithUrl($"{notificationApiUrl}/hubs/submissions")
    .WithAutomaticReconnect()
    .Build();

var gradedNotification =
    new TaskCompletionSource<SubmissionNotification>(
        TaskCreationOptions.RunContinuationsAsynchronously);
connection.On<SubmissionNotification>(
    "SubmissionGraded",
    notification =>
    {
        Console.WriteLine(
            $"SignalR: submission {notification.SubmissionId} " +
            $"da cham xong, score={notification.Score}");
        gradedNotification.TrySetResult(notification);
    });

await connection.StartAsync();
Console.WriteLine("Da ket noi Notification.Api qua SignalR.");

using var createResponse = await submissionHttp.PostAsJsonAsync(
    "/api/submissions",
    new SubmitAssignmentRequest(
        AssignmentId: 1,
        StudentId: "SV001",
        AnswerText: "Pub/sub giup worker phat su kien va nhieu dich vu " +
            "co the phan ung doc lap."));
if (createResponse.StatusCode != HttpStatusCode.Accepted)
{
    Console.WriteLine(
        $"Khong tao duoc submission: {(int)createResponse.StatusCode}");
    return;
}

var accepted = await createResponse.Content
    .ReadFromJsonAsync<SubmissionAcceptedResponse>();
if (accepted is null)
{
    Console.WriteLine("Khong doc duoc phan hoi tu Submission.Api.");
    return;
}

Console.WriteLine(
    $"Submission.Api tra ve: {accepted.SubmissionId} - {accepted.Status}");
var id = accepted.SubmissionId.ToString();
connection.Reconnected += async _ =>
{
    await connection.InvokeAsync("WatchSubmission", id);
};
await connection.InvokeAsync("WatchSubmission", id);
Console.WriteLine("Dang cho event SubmissionGraded qua Notification.Api...");

var resultUrl = $"/api/submissions/{id}/notifications";
var existing = await ReadNotificationAsync(notificationHttp, resultUrl);
if (existing is not null &&
    gradedNotification.TrySetResult(existing))
{
    Console.WriteLine($"HTTP doc lai: score={existing.Score}");
}

var completed = await Task.WhenAny(
    gradedNotification.Task,
    Task.Delay(TimeSpan.FromSeconds(15)));
if (completed != gradedNotification.Task)
{
    var saved = await ReadNotificationAsync(notificationHttp, resultUrl);
    if (saved is null)
    {
        Console.WriteLine("Qua thoi gian cho event SubmissionGraded.");
    }
    else if (gradedNotification.TrySetResult(saved))
    {
        Console.WriteLine($"HTTP doc lai sau timeout: score={saved.Score}");
    }
}

static async Task<SubmissionNotification?> ReadNotificationAsync(
    HttpClient http,
    string url)
{
    using var response = await http.GetAsync(url);
    if (response.StatusCode == HttpStatusCode.NotFound)
    {
        return null;
    }

    response.EnsureSuccessStatusCode();
    return await response.Content
        .ReadFromJsonAsync<SubmissionNotification>();
}

public sealed record SubmissionNotification(
    int SubmissionId,
    string StudentId,
    int Score,
    string Status,
    DateTimeOffset GradedAt);
