using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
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

// CreateBuilder already loads JSON, environment, then command-line configuration.
// Keep that order so a command-line value overrides the environment.
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";

builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
    .AddCheck<BackendReachableHealthCheck>("backend", tags: ["ready"]);

builder.Services.AddHttpClient("Backend", client =>
    {
        client.BaseAddress = new Uri(backendUrl);
        // Do not set HttpClient.Timeout: the resilience handler owns both timeout budgets.
    })
    .AddStandardResilienceHandler(options =>
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(15);
        options.Retry.MaxRetryAttempts = 3;
        options.Retry.BackoffType = Polly.DelayBackoffType.Exponential;
        options.Retry.Delay = TimeSpan.FromSeconds(1);
        options.Retry.UseJitter = true;
    });

var app = builder.Build();
var runMode = builder.Configuration["RunMode"] ?? "appsettings.json";

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "webapi" }));
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.MapGet("/api/config", () => Results.Ok(new
{
    student = StudentInfo.Mssv,
    runMode,
    backendUrl
}));

app.MapGet("/api/status", async (IHttpClientFactory factory, CancellationToken cancellationToken) =>
{
    var client = factory.CreateClient("Backend");
    var started = System.Diagnostics.Stopwatch.StartNew();
    using var response = await client.GetAsync("/api/worker/status", cancellationToken);
    started.Stop();
    response.EnsureSuccessStatusCode();
    var backend = await response.Content.ReadFromJsonAsync<BackendStatus>(cancellationToken);
    return Results.Ok(new
    {
        student = StudentInfo.Mssv,
        webapi = Environment.MachineName,
    processId = Environment.ProcessId,
        runMode,
        elapsedMs = started.ElapsedMilliseconds,
        backend
    });
});

app.MapPost("/api/tasks", async (IHttpClientFactory factory, CancellationToken cancellationToken) =>
{
    var client = factory.CreateClient("Backend");
    using var response = await client.PostAsync("/api/worker/tasks", content: null, cancellationToken);
    response.EnsureSuccessStatusCode();
    var result = await response.Content.ReadFromJsonAsync<TaskAccepted>(cancellationToken);
    return Results.Accepted(value: result);
});

app.Run();

public sealed record BackendStatus(string Student, string Backend, int ProcessId, int Calls, int TasksReceived, string RunMode);
public sealed record TaskAccepted(bool Accepted, int TasksReceived);

public sealed class BackendReachableHealthCheck(IHttpClientFactory factory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await factory.CreateClient("Backend").GetAsync("/health", cancellationToken);
            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy("Backend is reachable.")
                : HealthCheckResult.Unhealthy($"Backend returned {(int)response.StatusCode}.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("Backend is not reachable.", exception);
        }
    }
}

public partial class Program;
