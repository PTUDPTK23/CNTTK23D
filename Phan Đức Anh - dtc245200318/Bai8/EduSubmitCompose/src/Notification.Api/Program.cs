using EduSubmit.Contracts;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Notification.Api;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddSignalR();
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<NotificationConsumer>();
var app = builder.Build();
app.MapHealthChecks("/health");
app.MapHub<NotificationHub>("/hubs/submissions");
app.MapGet("/", () => new { service = "Notification.Api (Bai 8)", student = StudentInfo.Mssv, machine = Environment.MachineName });
app.MapGet("/api/submissions/{id:int}/notifications", (int id, NotificationStore store) =>
{
    var message = store.Find(id);
    return message is null ? Results.NotFound() : Results.Ok(message);
});
app.Run();
return 0;
