using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Polly;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try
    {
        var r = await probe.GetAsync("http://localhost:8080/health");
        return r.IsSuccessStatusCode ? 0 : 1;
    }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables("DEMO_");
builder.Configuration.AddCommandLine(args);

var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
var runMode = builder.Configuration["RunMode"] ?? "(khong co)";

builder.Services.AddHealthChecks()
    .AddCheck<BackendReachableCheck>("backend", tags: ["ready"]);

builder.Services.AddHttpClient("Backend", client =>
{
    client.BaseAddress = new Uri(backendUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
})
.AddStandardResilienceHandler(options =>
{
    options.AttemptTimeout.Timeout = TimeSpan.FromMilliseconds(800);
    options.Retry.MaxRetryAttempts = 3;
    options.Retry.Delay = TimeSpan.FromMilliseconds(200);
    options.Retry.BackoffType = DelayBackoffType.Exponential;
    options.Retry.UseJitter = true;
    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(4);
    options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(10);
});

builder.Services.AddHttpClient("BackendNoRetry", c =>
{
    c.BaseAddress = new Uri(backendUrl);
    c.Timeout = TimeSpan.FromSeconds(2);
});

var app = builder.Build();
app.Logger.LogInformation("{Tag} WebApi khoi dong. RunMode={RunMode}, BackendUrl={BackendUrl}, May={Machine}",
    StudentInfo.Tag, runMode, backendUrl, Environment.MachineName);

app.MapHealthChecks("/health", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new() { Predicate = c => c.Tags.Contains("ready") });

app.MapGet("/", () => $"WebApi (Bai 8) {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");
app.MapGet("/api/config", () => Results.Ok(new { student = StudentInfo.Mssv, runMode, backendUrl, machine = Environment.MachineName }));

app.MapGet("/api/status", async (IHttpClientFactory factory, CancellationToken ct) =>
{
    var http = factory.CreateClient("Backend");
    var sw = Stopwatch.StartNew();
    try
    {
        var backend = await http.GetFromJsonAsync<BackendWork>("/api/work", ct);
        return Results.Ok(new { student = StudentInfo.Mssv, webapi = Environment.MachineName, elapsedMs = sw.ElapsedMilliseconds, backend });
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        return Results.Problem(
            title: "Backend khong tra loi",
            detail: $"Sau {sw.ElapsedMilliseconds} ms (da thu lai theo chinh sach). Loi: {ex.GetType().Name}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapPost("/api/jobs", async (JobRequest job, HttpRequest req, IHttpClientFactory factory, ILogger<Program> log, CancellationToken ct) =>
{
    var key = req.Headers["Idempotency-Key"].ToString();
    var clientName = req.Headers["X-No-Retry"] == "1" ? "BackendNoRetry" : "Backend";
    var http = factory.CreateClient(clientName);

    var sw = Stopwatch.StartNew();
    using var msg = new HttpRequestMessage(HttpMethod.Post, "/api/tasks")
    {
        Content = JsonContent.Create(new { jobId = job.JobId, title = job.Title })
    };
    if (!string.IsNullOrEmpty(key)) msg.Headers.Add("Idempotency-Key", key);

    try
    {
        var resp = await http.SendAsync(msg, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        log.LogInformation("{Tag} POST /api/jobs job={JobId} key={Key} client={Client} -> {Status} ({Ms} ms)",
            StudentInfo.Tag, job.JobId, string.IsNullOrEmpty(key) ? "(khong co)" : key, clientName, (int)resp.StatusCode, sw.ElapsedMilliseconds);
        return Results.Content(body, "application/json", statusCode: (int)resp.StatusCode);
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        return Results.Problem(title: "Khong gui duoc job sang Backend", detail: ex.Message, statusCode: 503);
    }
});

app.Run();
return 0;

public sealed record JobRequest(int JobId, string Title);
public sealed record BackendWork(string Student, string Backend, int ProcessId, long Calls, int TasksReceived, int TasksProcessed);

public sealed class BackendReachableCheck(IHttpClientFactory factory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            var r = await factory.CreateClient("BackendNoRetry").GetAsync("/health", ct);
            return r.StatusCode == HttpStatusCode.OK
                ? HealthCheckResult.Healthy("Backend tra loi 200")
                : HealthCheckResult.Unhealthy($"Backend tra {(int)r.StatusCode}");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy($"Khong goi duoc Backend: {ex.GetType().Name}");
        }
    }
}
