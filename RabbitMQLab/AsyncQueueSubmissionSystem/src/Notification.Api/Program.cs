var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<RabbitMqGradedEventSubscriber>();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "Notification.Api",
    status = "running"
}));
app.MapGet("/api/submissions/{submissionId:int}/notifications", (
    int submissionId,
    NotificationStore store) =>
{
    var notification = store.Get(submissionId);
    return notification is null
        ? Results.NotFound()
        : Results.Ok(notification);
});
app.MapHub<SubmissionHub>("/hubs/submissions");

app.Run();
