using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Polly;
using Polly.Timeout;

if (args.Contains("--health")) return await HealthProbe.RunAsync();
var builder = WebApplication.CreateBuilder(args);
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
var runMode = builder.Configuration["RunMode"] ?? "appsettings.json";
ILogger? retryLog = null;
builder.Services.AddHealthChecks().AddCheck<BackendHealth>("backend", tags: ["ready"]);
builder.Services.AddHttpClient("Probe", client =>
{
    client.BaseAddress = new Uri(backendUrl);
    client.Timeout = TimeSpan.FromSeconds(2);
});
builder.Services.AddHttpClient("Backend", client => client.BaseAddress = new Uri(backendUrl))
    .AddStandardResilienceHandler(options =>
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(15);
        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(15);
        options.Retry.MaxRetryAttempts = 3;
        options.Retry.Delay = TimeSpan.FromSeconds(1);
        options.Retry.BackoffType = DelayBackoffType.Exponential;
        options.Retry.UseJitter = true;
        options.Retry.OnRetry = attempt =>
        {
            retryLog?.LogWarning("{Tag} Thu lai lan {Attempt} sau {Delay} ms. Ly do: {Reason}",
                StudentInfo.Tag, attempt.AttemptNumber + 1, (int)attempt.RetryDelay.TotalMilliseconds,
                attempt.Outcome.Exception?.GetType().Name ?? $"HTTP {(int)attempt.Outcome.Result!.StatusCode}");
            return ValueTask.CompletedTask;
        };
    });
var app = builder.Build();
retryLog = app.Logger;
app.MapHealthChecks("/health", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new() { Predicate = check => check.Tags.Contains("ready") });
app.MapGet("/", () => new { student = StudentInfo.Mssv });
app.MapGet("/api/config", () => new { student = StudentInfo.Mssv, runMode, backendUrl, machine = Environment.MachineName });
app.MapGet("/api/status", async (IHttpClientFactory factory, CancellationToken ct) =>
{
    var watch = Stopwatch.StartNew();
    try
    {
        var backend = await factory.CreateClient("Backend").GetFromJsonAsync<JsonElement>("/api/work", ct);
        return Results.Ok(new { student = StudentInfo.Mssv, elapsedMs = watch.ElapsedMilliseconds, backend });
    }
    catch (Exception error) when (!ct.IsCancellationRequested && BackendFailed(error))
    {
        return Results.Problem("Backend khong tra loi", statusCode: 503);
    }
});
var nextId = StudentInfo.IdBase;
app.MapPost("/api/jobs", async (CreateJob job, HttpRequest request, IHttpClientFactory factory, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(job.Title)) return Results.BadRequest();
    var jobId = Interlocked.Increment(ref nextId);
    var key = request.Headers["Idempotency-Key"].ToString();
    using var message = new HttpRequestMessage(HttpMethod.Post, "/api/tasks")
    {
        Content = JsonContent.Create(new BackendTask(jobId, job.Title))
    };
    if (key.Length > 0) message.Headers.TryAddWithoutValidation("Idempotency-Key", key);
    var watch = Stopwatch.StartNew();
    try
    {
        using var response = await factory.CreateClient("Backend").SendAsync(message, ct);
        if (!response.IsSuccessStatusCode) return Results.Problem("Backend khong tra loi", statusCode: 503);
        var backend = await response.Content.ReadFromJsonAsync<BackendResult>(ct);
        return Results.Json(new { student = StudentInfo.Mssv, jobId, idempotencyKey = key,
            elapsedMs = watch.ElapsedMilliseconds, backend }, statusCode: (int)response.StatusCode);
    }
    catch (Exception error) when (!ct.IsCancellationRequested && BackendFailed(error))
    {
        return Results.Problem("Backend khong tra loi", statusCode: 503);
    }
});
app.Run(builder.Configuration["urls"] ?? "http://localhost:5000");
return 0;

static bool BackendFailed(Exception error) =>
    error is HttpRequestException or TimeoutRejectedException or Polly.CircuitBreaker.BrokenCircuitException;

sealed class BackendHealth(IHttpClientFactory factory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct)
    {
        try
        {
            using var response = await factory.CreateClient("Probe").GetAsync("/health", ct);
            return response.IsSuccessStatusCode ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy("Khong goi duoc Backend", error);
        }
    }
}
