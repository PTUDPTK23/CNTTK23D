using Bai7.Common;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR;

if (args.Contains("--health"))
{
    try
    {
        using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1;
    }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.WebHost.UseUrls(builder.Configuration["urls"] ?? "http://localhost:5300");
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<GradedEventSubscriber>();

var app = builder.Build();
app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Ok(new { service = "Notification.Api", student = StudentInfo.Mssv, status = "running" }));
app.MapGet("/api/submissions/{id:int}/notifications", (int id, NotificationStore store) =>
    store.Get(id) is { } item ? Results.Ok(item) : Results.NotFound());
app.MapHub<SubmissionHub>("/hubs/submissions");
app.Run();
return 0;

public sealed class SubmissionHub(NotificationStore store) : Hub
{
    public async Task WatchSubmission(int submissionId)
    {
        if (submissionId < 1)
            throw new HubException("Ma bai nop khong hop le.");

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(submissionId), Context.ConnectionAborted);
        // A fast result may already be available by the time the REST client joins.
        if (store.Get(submissionId) is { } existing)
            await Clients.Caller.SendAsync("SubmissionGraded", existing, Context.ConnectionAborted);
    }

    internal static string GroupName(int id) => $"submission:{id}";
}
