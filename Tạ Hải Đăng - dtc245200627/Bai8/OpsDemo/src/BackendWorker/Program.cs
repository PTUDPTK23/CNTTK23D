using Shared;

if (args.Contains("--health", StringComparer.Ordinal))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try
    {
        var response = await probe.GetAsync("http://localhost:8080/health");
        Environment.Exit(response.IsSuccessStatusCode ? 0 : 1);
    }
    catch
    {
        Environment.Exit(1);
    }
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHostedService<BackendWorker.Worker>();
builder.Services.AddHealthChecks().AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy(), tags: ["ready"]);
var app = builder.Build();
var calls = 0;
var tasksReceived = 0;
var runMode = builder.Configuration["RunMode"] ?? "appsettings.json";

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "backendworker" }));
app.MapGet("/api/worker/status", () => Results.Ok(new
{
    student = StudentInfo.Mssv,
    backend = Environment.MachineName,
    processId = Environment.ProcessId,
    calls = Interlocked.Increment(ref calls),
    tasksReceived = Volatile.Read(ref tasksReceived),
    runMode
}));

app.MapPost("/api/worker/tasks", () =>
{
    var received = Interlocked.Increment(ref tasksReceived);
    return Results.Accepted(value: new { accepted = true, tasksReceived = received });
});

app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Run();

public partial class Program;
