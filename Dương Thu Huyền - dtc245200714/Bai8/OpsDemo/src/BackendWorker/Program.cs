using System.Collections.Concurrent;
using Shared;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<JobStore>();
builder.Services.AddHostedService<Heartbeat>();
var app = builder.Build();
app.MapGet("/health", () => Results.Ok(new { student = StudentInfo.Mssv, status = "alive" }));
app.MapGet("/health/ready", (JobStore store) => Results.Ok(new { status = "ready", tasks = store.Count }));
app.MapGet("/api/status", (JobStore store) => new { student = StudentInfo.Mssv, tasks = store.Count });
app.MapGet("/api/jobs", (JobStore store) => store.All());
app.MapPost("/api/jobs", async (JobRequest request, HttpRequest http, JobStore store, IConfiguration config, ILogger<Program> log) =>
{
    if (string.IsNullOrWhiteSpace(request.Text)) return Results.BadRequest();
    var key = http.Headers["Idempotency-Key"].ToString();
    var result = store.Create(request.Text, key);
    log.LogInformation("{Tag} Job {JobId} task {TaskNumber}", StudentInfo.Tag, result.JobId, result.TaskNumber);
    // Simulate a lost reply after the job has already been recorded.
    if (config.GetValue<bool>("LoseReply") && store.LoseFirstReply())
        await Task.Delay(TimeSpan.FromSeconds(5));
    return Results.Ok(result);
});
app.Run(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") is null ? "http://localhost:5100" : null);
public sealed class JobStore
{
    private readonly object gate = new();
    private readonly Dictionary<string, JobResult> keyed = new();
    private readonly List<JobResult> jobs = new();
    private bool lost;
    public int Count { get { lock(gate) return jobs.Count; } }
    public JobResult[] All() { lock(gate) return jobs.ToArray(); }
    public JobResult Create(string text, string key)
    {
        lock(gate)
        {
            if (key.Length > 0 && keyed.TryGetValue(key, out var existing)) return existing;
            var n = jobs.Count + 1;
            var result = new JobResult($"714-{n}", n, text);
            jobs.Add(result);
            if (key.Length > 0) keyed[key] = result;
            return result;
        }
    }
    public bool LoseFirstReply() { lock(gate) { if (lost) return false; lost = true; return true; } }
}
public sealed class Heartbeat(ILogger<Heartbeat> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try { while (!stoppingToken.IsCancellationRequested) { log.LogInformation("{Tag} Backend dang chay", StudentInfo.Tag); await Task.Delay(30000, stoppingToken); } }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        finally { log.LogInformation("{Tag} Backend dung em", StudentInfo.Tag); }
    }
}
