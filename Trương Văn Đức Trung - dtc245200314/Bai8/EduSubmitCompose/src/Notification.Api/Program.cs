using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using EduSubmit.Contracts;
using static EduSubmit.Contracts.StudentInfo;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<GradedEventSubscriber>();
var app = builder.Build();
app.MapGet("/", () => new { service = "Notification.Api", student = Mssv, status = "running" });
app.MapGet("/api/submissions/{id:int}/notifications", (int id, NotificationStore store) =>
    store.Get(id) is { } item ? Results.Ok(item) : Results.NotFound());
app.MapHub<SubmissionHub>("/hubs/submissions");
app.Run();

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
