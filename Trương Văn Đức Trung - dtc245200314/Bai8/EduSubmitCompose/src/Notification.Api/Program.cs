using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using EduSubmit.Contracts;
using static EduSubmit.Contracts.StudentInfo;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch (HttpRequestException) { return 1; }
    catch (TaskCanceledException) { return 1; }
}
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<GradedEventSubscriber>();
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");
app.MapGet("/", () => new { service = "Notification.Api", student = Mssv, machine = Environment.MachineName, status = "running" });
app.MapGet("/api/submissions/{id:int}/notifications", (int id, NotificationStore store) =>
    store.Get(id) is { } item ? Results.Ok(item) : Results.NotFound());
app.MapHub<SubmissionHub>("/hubs/submissions");
app.Run();
return 0;

public sealed class NotificationStore
{
    readonly ConcurrentDictionary<int, SubmissionNotification> items = new();
    public SubmissionNotification? Get(int id) => items.GetValueOrDefault(id);
    public bool Save(SubmissionNotification item) => items.TryAdd(item.SubmissionId, item);
}

public sealed class SubmissionHub : Hub
{
    public static string GroupName(int id) => $"submission:{id}";
    public async Task WatchSubmission(int submissionId)
    {
        if (submissionId <= 0) throw new HubException("Ma bai khong hop le.");
        var group = GroupName(submissionId);
        await Groups.AddToGroupAsync(Context.ConnectionId, group);
        Log($"Theo doi {group}");
    }
}
