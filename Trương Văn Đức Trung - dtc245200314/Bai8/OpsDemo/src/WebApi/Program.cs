using System.Diagnostics;
if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch (HttpRequestException) { return 1; }
    catch (TaskCanceledException) { return 1; }
}
var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables("DEMO_");
builder.Configuration.AddCommandLine(args);
var runMode = builder.Configuration["RunMode"] ?? "(khong co)";
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
builder.Services.AddTransient<RetryHandler>();
builder.Services.AddHttpClient("Backend", c => {
    c.BaseAddress = new Uri(backendUrl);
    c.Timeout = Timeout.InfiniteTimeSpan;
}).AddHttpMessageHandler<RetryHandler>();
builder.Services.AddHealthChecks().AddCheck<BackendReachableCheck>("backend", tags: ["ready"]);
builder.Services.AddHttpClient("BackendNoRetry", c => {
    c.BaseAddress = new Uri(backendUrl);
    c.Timeout = TimeSpan.FromSeconds(2);
});
var app = builder.Build();
app.MapHealthChecks("/health", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new() { Predicate = c => c.Tags.Contains("ready") });
app.MapGet("/", () => $"WebApi {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");
app.Logger.LogInformation("{Tag} WebApi khoi dong. RunMode={RunMode}, BackendUrl={BackendUrl}, May={Machine}", StudentInfo.Tag, runMode, backendUrl, Environment.MachineName);
app.MapGet("/api/config", () => new { student = StudentInfo.Mssv, runMode, backendUrl, machine = Environment.MachineName });
app.MapGet("/api/status", async (IHttpClientFactory factory, CancellationToken ct) => {
    var sw = Stopwatch.StartNew();
    try {
        var backend = await factory.CreateClient("Backend").GetFromJsonAsync<BackendWork>("/api/work", ct);
        return Results.Ok(new { student = StudentInfo.Mssv, webapi = Environment.MachineName, elapsedMs = sw.ElapsedMilliseconds, backend });
    } catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or TimeoutException) {
        return Results.Problem(title: "Backend khong tra loi", detail: $"Sau {sw.ElapsedMilliseconds} ms. Loi: {ex.GetType().Name}", statusCode: 503);
    }
});
int nextJobId = StudentInfo.IdBase;
app.MapPost("/api/jobs", async (CreateJobRequest request, HttpRequest incoming, IHttpClientFactory factory, CancellationToken ct) => {
    if (string.IsNullOrWhiteSpace(request.Title)) return Results.BadRequest();
    int jobId = Interlocked.Increment(ref nextJobId);
    string key = incoming.Headers["Idempotency-Key"].ToString();
    using var message = new HttpRequestMessage(HttpMethod.Post, "/api/tasks") { Content = JsonContent.Create(new BackendTask(jobId, request.Title)) };
    if (!string.IsNullOrWhiteSpace(key)) message.Headers.Add("Idempotency-Key", key);
    var sw = Stopwatch.StartNew();
    try {
        using var response = await factory.CreateClient("Backend").SendAsync(message, ct);
        var body = response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<BackendTaskResult>(ct) : null;
        app.Logger.LogInformation("{Tag} Job={JobId} Key={Key} HTTP={Status} ElapsedMs={Elapsed}", StudentInfo.Tag, jobId, key, (int)response.StatusCode, sw.ElapsedMilliseconds);
        return Results.Json(new { student = StudentInfo.Mssv, jobId, idempotencyKey = key, elapsedMs = sw.ElapsedMilliseconds, backend = body }, statusCode: (int)response.StatusCode);
    } catch (Exception ex) when (ex is HttpRequestException or TimeoutException or TaskCanceledException) {
        return Results.Problem(title: "Backend khong tra loi", detail: ex.GetType().Name, statusCode: 503);
    }
});
app.Run();
return 0;
public sealed record BackendWork(string Student, string Backend, int ProcessId, long Calls, int TasksReceived, int TasksProcessed);
public sealed class BackendReachableCheck(IHttpClientFactory factory) : Microsoft.Extensions.Diagnostics.HealthChecks.IHealthCheck
{
    public async Task<Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult> CheckHealthAsync(
        Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            using var r = await factory.CreateClient("BackendNoRetry").GetAsync("/health", ct);
            return r.IsSuccessStatusCode
                ? Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy("Backend tra loi")
                : Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Unhealthy($"HTTP {(int)r.StatusCode}");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Unhealthy(ex.GetType().Name);
        }
    }
}
public sealed record CreateJobRequest(string Title);
public sealed record BackendTask(int JobId, string Title);
public sealed record BackendTaskResult(int TaskNo, int JobId, string Title, string Backend, bool Replay);
