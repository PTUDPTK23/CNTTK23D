using System.Collections.Concurrent;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;

if (args.Contains("--health"))
{
    try
    {
        using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        var response = await probe.GetAsync("http://localhost:8080/health");
        Environment.Exit(response.IsSuccessStatusCode ? 0 : 1);
    }
    catch (HttpRequestException) { Environment.Exit(1); }
    catch (TaskCanceledException) { Environment.Exit(1); }
    return;
}
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://localhost:5300");
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<RabbitMqGradedEventSubscriber>();
var app = builder.Build();
app.MapGet("/health", () => Results.Text("Healthy"));
app.MapGet("/", () => Results.Ok(new { service = "Notification.Api", student = StudentInfo.Mssv }));
app.MapGet("/api/submissions/{submissionId:int}/notifications", (int submissionId, NotificationStore store) =>
    store.TryGet(submissionId, out var notification) ? Results.Ok(notification) : Results.NotFound());
app.MapHub<SubmissionHub>("/hubs/submissions");
app.Run();

public sealed class NotificationStore
{
    private readonly ConcurrentDictionary<int, SubmissionNotification> _items = new();
    public void Save(SubmissionNotification item) => _items[item.SubmissionId] = item;
    public bool TryGet(int submissionId, out SubmissionNotification? notification) => _items.TryGetValue(submissionId, out notification);
}

public sealed class SubmissionHub : Hub
{
    public Task WatchSubmission(int submissionId) => Groups.AddToGroupAsync(Context.ConnectionId, SubmissionGroups.ForSubmission(submissionId));
}

public static class SubmissionGroups
{
    public static string ForSubmission(int submissionId) => $"submission:{submissionId}";
}
