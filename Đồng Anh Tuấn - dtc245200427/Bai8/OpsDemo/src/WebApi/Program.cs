using System.Diagnostics;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

if (args.Contains("--health"))
{
    try
    {
        using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        var response = await probe.GetAsync("http://localhost:8080/health");
        return response.IsSuccessStatusCode ? 0 : 1;
    }
    catch (HttpRequestException) { return 1; }
    catch (TaskCanceledException) { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
 builder.Logging.ClearProviders();
 builder.Logging.AddConsole();
builder.Configuration.AddEnvironmentVariables("DEMO_");
builder.Configuration.AddCommandLine(args);
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
var retryLogger = LoggerFactory.Create(b => b.AddConsole()).CreateLogger("BackendRetry");

builder.Services.AddHttpClient("Backend", client =>
{
    client.BaseAddress = new Uri(backendUrl);
})
.AddHttpMessageHandler(sp => new RetryHandler(sp.GetRequiredService<ILogger<RetryHandler>>()));
builder.Services.AddHttpClient("Probe", client =>
{
    client.BaseAddress = new Uri(backendUrl);
    client.Timeout = TimeSpan.FromSeconds(2);
});
builder.Services.AddHealthChecks().AddCheck<BackendReachableCheck>("backend", tags: ["ready"]);
var app = builder.Build();

app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });
app.MapGet("/api/config", () => new {
    student = StudentInfo.Mssv, runMode = app.Configuration["RunMode"],
    backendUrl, machine = Environment.MachineName
});
app.MapGet("/api/status", async (IHttpClientFactory factory, ILogger<Program> logger, CancellationToken ct) =>
{
    var sw = Stopwatch.StartNew();
    try
    {
        var backend = await factory.CreateClient("Backend").GetFromJsonAsync<object>("/api/work", ct);
        logger.LogInformation("{Tag} GET /api/status sau {ElapsedMs} ms", StudentInfo.Tag, sw.ElapsedMilliseconds);
        return Results.Ok(new { student = StudentInfo.Mssv, webapi = Environment.MachineName,
            elapsedMs = sw.ElapsedMilliseconds, backend });
    }
    catch (Exception ex) when (ex is HttpRequestException or TimeoutException or TaskCanceledException)
    {
        logger.LogWarning("{Tag} /api/status that bai: {Reason}", StudentInfo.Tag, ex.GetType().Name);
        return Results.Json(new { student = StudentInfo.Mssv, error = ex.GetType().Name,
            elapsedMs = sw.ElapsedMilliseconds }, statusCode: 503);
    }
});
app.MapPost("/api/jobs", async (JobRequest job, HttpContext context, IHttpClientFactory factory, ILogger<Program> logger, CancellationToken ct) =>
{
    var sw = Stopwatch.StartNew();
    using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks") { Content = JsonContent.Create(job) };
    if (context.Request.Headers.TryGetValue("Idempotency-Key", out var key))
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key.ToString());
    try
    {
        using var response = await factory.CreateClient("Backend").SendAsync(request, ct);
        var content = await response.Content.ReadAsStringAsync(ct);
        logger.LogInformation("{Tag} POST /api/jobs job={JobId} -> Backend {Status} sau {ElapsedMs} ms",
            StudentInfo.Tag, job.JobId, (int)response.StatusCode, sw.ElapsedMilliseconds);
        return Results.Content(content, "application/json", statusCode: (int)response.StatusCode);
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        return Results.Json(new { student = StudentInfo.Mssv, error = ex.GetType().Name }, statusCode: 503);
    }
});
app.Run();
return 0;

public record JobRequest(int JobId);
public class BackendReachableCheck(IHttpClientFactory factory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await factory.CreateClient("Probe").GetAsync("/health", cancellationToken);
            return response.IsSuccessStatusCode ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
        }
        catch (Exception ex) when (ex is HttpRequestException or TimeoutException or TaskCanceledException)
        {
            return HealthCheckResult.Unhealthy("Backend chua san sang", ex);
        }
    }
}
