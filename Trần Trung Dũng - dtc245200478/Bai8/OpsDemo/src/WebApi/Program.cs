using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Polly;
using Polly.Timeout;

if (args.Contains("--health")) { Environment.ExitCode = await HealthProbe.RunAsync(); return; }

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables("DEMO_").AddCommandLine(args);
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
ILogger? retryLogger = null;
builder.Services.AddHttpClient("Backend", c => c.BaseAddress = new Uri(backendUrl))
    .AddStandardResilienceHandler(options =>
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(15);
        options.Retry.MaxRetryAttempts = 3;
        options.Retry.Delay = TimeSpan.FromSeconds(1);
        options.Retry.BackoffType = DelayBackoffType.Exponential;
        options.Retry.UseJitter = true;
        options.Retry.OnRetry = a =>
        {
            retryLogger?.LogWarning("{Tag} Thu lai lan {Attempt} sau {DelayMs} ms. Ly do: {Reason}",
                StudentInfo.Tag, a.AttemptNumber + 1, (int)a.RetryDelay.TotalMilliseconds,
                a.Outcome.Exception?.GetType().Name ?? $"HTTP {(int)a.Outcome.Result!.StatusCode}");
            return ValueTask.CompletedTask;
        };
    });
builder.Services.AddHttpClient("Probe", c =>
{
    c.BaseAddress = new Uri(backendUrl);
    c.Timeout = TimeSpan.FromSeconds(2);
});
builder.Services.AddHealthChecks().AddCheck<BackendCheck>("backend", tags: ["ready"]);
var app = builder.Build();
retryLogger = app.Logger;
var student = StudentInfo.Mssv;
var lastJob = StudentInfo.JobBase;
app.MapHealthChecks("/health", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new() { Predicate = c => c.Tags.Contains("ready") });
app.MapGet("/api/config", () => new
{
    student, runMode = app.Configuration["RunMode"], backendUrl, machine = Environment.MachineName
});
app.MapGet("/api/status", (IHttpClientFactory factory, CancellationToken ct) =>
    Forward(factory, new HttpRequestMessage(HttpMethod.Get, "/api/work"), null, ct));
app.MapPost("/api/jobs", (HttpRequest request, IHttpClientFactory factory, CancellationToken ct) =>
{
    var id = Interlocked.Increment(ref lastJob);
    var message = new HttpRequestMessage(HttpMethod.Post, "/api/tasks")
    {
        Content = JsonContent.Create(new { jobId = id })
    };
    if (request.Headers.TryGetValue("Idempotency-Key", out var key))
        message.Headers.Add("Idempotency-Key", key.ToString());
    return Forward(factory, message, id, ct);
});

async Task<IResult> Forward(IHttpClientFactory factory, HttpRequestMessage message, int? jobId, CancellationToken ct)
{
    using var request = message;
    using var client = factory.CreateClient("Backend");
    var sw = Stopwatch.StartNew();
    try
    {
        using var response = await client.SendAsync(request, ct);
        app.Logger.LogInformation("{Tag} {Method} {Path} job={JobId} HTTP {Status} sau {ElapsedMs} ms",
            StudentInfo.Tag, request.Method, request.RequestUri, jobId, (int)response.StatusCode, sw.ElapsedMilliseconds);
        if (response.IsSuccessStatusCode)
        {
            var backend = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
            return Results.Json(new { student, webapi = Environment.MachineName, processId = Environment.ProcessId,
                elapsedMs = sw.ElapsedMilliseconds, backend }, statusCode: (int)response.StatusCode);
        }
    }
    catch (Exception e) when (e is HttpRequestException or TimeoutRejectedException or Polly.CircuitBreaker.BrokenCircuitException)
    {
        app.Logger.LogWarning("{Tag} Backend: {Reason}", StudentInfo.Tag, e.Message);
    }
    return Results.Json(new { student, elapsedMs = sw.ElapsedMilliseconds, error = "Backend unavailable" }, statusCode: 503);
}

app.Logger.LogInformation("{Tag} WebApi PID={PID} -> {Backend}", StudentInfo.Tag, Environment.ProcessId, backendUrl);
app.Run();

sealed class BackendCheck(IHttpClientFactory factory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct)
    {
        using var client = factory.CreateClient("Probe");
        using var response = await client.GetAsync("/health", ct);
        return response.IsSuccessStatusCode ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
    }
}
