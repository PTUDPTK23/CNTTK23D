using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Http.Resilience;
using OpsDemo.Shared;
using Polly;
using Polly.Timeout;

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
builder.Configuration.AddEnvironmentVariables("DEMO_");
builder.Configuration.AddCommandLine(args);
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
var runMode = builder.Configuration["RunMode"] ?? "(không có)";
ILogger? retryLogger = null;

builder.Services.AddHealthChecks().AddCheck<BackendReachableCheck>("backend", tags: ["ready"]);
builder.Services.AddHttpClient("Backend", client => client.BaseAddress = new Uri(backendUrl))
    .AddStandardResilienceHandler(options =>
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(15);
        options.Retry.MaxRetryAttempts = 3;
        options.Retry.BackoffType = DelayBackoffType.Exponential;
        options.Retry.Delay = TimeSpan.FromSeconds(1);
        options.Retry.UseJitter = true;
        options.Retry.OnRetry = args =>
        {
            var reason = args.Outcome.Exception?.GetType().Name ?? $"HTTP {(int?)args.Outcome.Result?.StatusCode}";
            retryLogger?.LogWarning("{Tag} Thu lai lan {Attempt} sau {DelayMs} ms. Ly do: {Reason}",
                StudentInfo.Tag, args.AttemptNumber + 1, args.RetryDelay.TotalMilliseconds, reason);
            return ValueTask.CompletedTask;
        };
    });
builder.Services.AddHttpClient("BackendNoRetry", client =>
{
    client.BaseAddress = new Uri(backendUrl);
    client.Timeout = TimeSpan.FromSeconds(2);
});

var app = builder.Build();
retryLogger = app.Logger;
app.Logger.LogInformation("{Tag} WebApi khoi dong. RunMode={RunMode}, BackendUrl={BackendUrl}, May={Machine}",
    StudentInfo.Tag, runMode, backendUrl, Environment.MachineName);
app.MapHealthChecks("/health", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new() { Predicate = check => check.Tags.Contains("ready") });
app.MapGet("/", () => $"WebApi (Bài 8) {StudentInfo.Tag} đang chạy trên máy {Environment.MachineName}.");
app.MapGet("/api/config", () => Results.Ok(new { student = StudentInfo.Mssv, runMode, backendUrl, machine = Environment.MachineName }));

var nextJobId = StudentInfo.IdBase;
app.MapGet("/api/status", async (IHttpClientFactory factory, CancellationToken ct) =>
{
    var http = factory.CreateClient("Backend");
    var sw = Stopwatch.StartNew();
    try
    {
        var backend = await http.GetFromJsonAsync<BackendWork>("/api/work", ct);
        return Results.Ok(new { student = StudentInfo.Mssv, webapi = Environment.MachineName, elapsedMs = sw.ElapsedMilliseconds, backend });
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or TimeoutRejectedException)
    {
        app.Logger.LogError("{Tag} /api/status THAT BAI sau {Elapsed} ms: {Error}", StudentInfo.Tag, sw.ElapsedMilliseconds, ex.GetType().Name);
        return Results.Problem(title: "Backend khong tra loi", detail: $"Da thu toi da 4 lan trong {sw.ElapsedMilliseconds} ms. Loi cuoi: {ex.GetType().Name}", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapPost("/api/jobs", async (CreateJobRequest request, HttpRequest incoming, IHttpClientFactory factory, CancellationToken ct) =>
{
    var jobId = Interlocked.Increment(ref nextJobId);
    var key = incoming.Headers["Idempotency-Key"].ToString();
    var sw = Stopwatch.StartNew();
    try
    {
        var attempts = string.IsNullOrWhiteSpace(key) ? 1 : 4;
        var http = factory.CreateClient("BackendNoRetry");
        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, "/api/tasks")
            {
                Content = JsonContent.Create(new BackendTask(jobId, request.Title))
            };
            if (!string.IsNullOrWhiteSpace(key)) message.Headers.Add("Idempotency-Key", key);

            try
            {
                using var response = await http.SendAsync(message, ct);
                if ((int)response.StatusCode >= 500 && attempt < attempts)
                {
                    app.Logger.LogWarning("{Tag} Job {JobId}: POST retry {Attempt}/3, HTTP {StatusCode}, key={Key}",
                        StudentInfo.Tag, jobId, attempt, (int)response.StatusCode, key);
                    await Task.Delay(TimeSpan.FromMilliseconds(150 * attempt), ct);
                    continue;
                }

                var body = await response.Content.ReadFromJsonAsync<BackendTaskResult>(ct);
                if (!response.IsSuccessStatusCode || body is null)
                    return Results.Problem(title: "Backend khong tra loi", detail: $"HTTP {(int)response.StatusCode}", statusCode: StatusCodes.Status503ServiceUnavailable);
                return Results.Json(new { student = StudentInfo.Mssv, jobId, idempotencyKey = key, attempts = attempt, elapsedMs = sw.ElapsedMilliseconds, backend = body }, statusCode: (int)response.StatusCode);
            }
            catch (Exception ex) when (attempt < attempts && !ct.IsCancellationRequested &&
                ex is HttpRequestException or TaskCanceledException)
            {
                app.Logger.LogWarning("{Tag} Job {JobId}: POST retry {Attempt}/3 after {Error}, key={Key}",
                    StudentInfo.Tag, jobId, attempt, ex.GetType().Name, key);
                await Task.Delay(TimeSpan.FromMilliseconds(150 * attempt), ct);
            }
        }
        return Results.Problem(title: "Backend khong tra loi", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or TimeoutRejectedException)
    {
        return Results.Problem(title: "Backend khong tra loi", detail: ex.GetType().Name, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();
return 0;

public sealed record CreateJobRequest(string Title);
public sealed record BackendWork(string Student, string Backend, int ProcessId, long Calls, int TasksReceived, int TasksProcessed);
public sealed record BackendTask(int JobId, string Title);
public sealed record BackendTaskResult(int TaskNo, int JobId, string Title, string Backend, bool Replay = false, bool Done = false);

public sealed class BackendReachableCheck(IHttpClientFactory factory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await factory.CreateClient("BackendNoRetry").GetAsync("/health", cancellationToken);
            return response.StatusCode == HttpStatusCode.OK
                ? HealthCheckResult.Healthy("Backend tra loi 200")
                : HealthCheckResult.Unhealthy($"Backend tra {(int)response.StatusCode}");
        }
        catch (Exception ex) { return HealthCheckResult.Unhealthy($"Khong goi duoc Backend: {ex.GetType().Name}"); }
    }
}
