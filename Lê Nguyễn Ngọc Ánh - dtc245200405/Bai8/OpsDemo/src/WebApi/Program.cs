using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables("DEMO_");
builder.Configuration.AddCommandLine(args);
string backend = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
string mode = builder.Configuration["RunMode"] ?? "appsettings.json";
builder.Services.AddHealthChecks();
builder.Services.AddHttpClient("Backend", c => { c.BaseAddress = new Uri(backend); c.Timeout = Timeout.InfiniteTimeSpan; });
builder.Services.AddHttpClient("Probe", c => { c.BaseAddress = new Uri(backend); c.Timeout = TimeSpan.FromSeconds(2); });
var app = builder.Build();
app.Logger.LogInformation("{Tag} WebApi khoi dong RunMode={Mode} BackendUrl={Url} May={Machine}", StudentInfo.Tag, mode, backend, Environment.MachineName);
app.MapHealthChecks("/health");
app.MapGet("/health/ready", async (IHttpClientFactory factory, CancellationToken ct) =>
{
    try
    {
        var r = await factory.CreateClient("Probe").GetAsync("/health", ct);
        return r.IsSuccessStatusCode ? Results.Text("Healthy") : Results.Text("Unhealthy", statusCode: 503);
    }
    catch (HttpRequestException) { return Results.Text("Unhealthy", statusCode: 503); }
    catch (OperationCanceledException) { return Results.Text("Unhealthy", statusCode: 503); }
});
app.MapGet("/", () => $"WebApi {StudentInfo.Tag} {Environment.MachineName}");
app.MapGet("/api/config", () => new { student = StudentInfo.Mssv, runMode = mode, backendUrl = backend, machine = Environment.MachineName });
async Task<HttpResponseMessage> Call(IHttpClientFactory factory, HttpMethod method, string path, object? body, string? key, CancellationToken ct)
{
    using var total = CancellationTokenSource.CreateLinkedTokenSource(ct);
    total.CancelAfter(TimeSpan.FromSeconds(15));
    for (int attempt = 1; ; attempt++)
    {
        using var perTry = CancellationTokenSource.CreateLinkedTokenSource(total.Token);
        perTry.CancelAfter(TimeSpan.FromSeconds(2));
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (!string.IsNullOrEmpty(key)) request.Headers.Add("Idempotency-Key", key);
        string reason;
        try
        {
            var response = await factory.CreateClient("Backend").SendAsync(request, perTry.Token);
            if ((int)response.StatusCode < 500 || attempt == 4) return response;
            reason = $"HTTP {(int)response.StatusCode}";
            response.Dispose();
        }
        catch (Exception e) when ((e is HttpRequestException or OperationCanceledException) && !total.IsCancellationRequested)
        {
            if (attempt == 4) throw;
            reason = e.GetType().Name;
        }
        int delay = (int)(1000 * Math.Pow(2, attempt - 1)) + Random.Shared.Next(0, 200);
        app.Logger.LogWarning("{Tag} Thu lai lan {Attempt} sau {DelayMs} ms. Ly do: {Reason}", StudentInfo.Tag, attempt, delay, reason);
        await Task.Delay(delay, total.Token);
    }
}
app.MapGet("/api/status", async (IHttpClientFactory factory, CancellationToken ct) =>
{
    var watch = Stopwatch.StartNew();
    try
    {
        using var r = await Call(factory, HttpMethod.Get, "/api/work", null, null, ct);
        if (!r.IsSuccessStatusCode) return Results.Problem("Backend khong tra loi", statusCode: 503);
        var data = await r.Content.ReadFromJsonAsync<object>(ct);
        return Results.Ok(new { student = StudentInfo.Mssv, webapi = Environment.MachineName, elapsedMs = watch.ElapsedMilliseconds, backend = data });
    }
    catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
    { return Results.Problem($"Backend: {e.GetType().Name}", statusCode: 503); }
});
int nextJob = StudentInfo.IdBase;
app.MapPost("/api/jobs", async (JobRequest request, HttpRequest incoming, IHttpClientFactory factory, CancellationToken ct) =>
{
    int jobId = Interlocked.Increment(ref nextJob);
    string key = incoming.Headers["Idempotency-Key"].ToString();
    var watch = Stopwatch.StartNew();
    try
    {
        using var r = await Call(factory, HttpMethod.Post, "/api/tasks", new { jobId, request.Title }, key, ct);
        if (!r.IsSuccessStatusCode) return Results.Problem("Backend khong tra loi", statusCode: 503);
        var data = await r.Content.ReadFromJsonAsync<object>(ct);
        return Results.Json(new { student = StudentInfo.Mssv, jobId, idempotencyKey = key, elapsedMs = watch.ElapsedMilliseconds, backend = data }, statusCode: (int)r.StatusCode);
    }
    catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
    { return Results.Problem($"Backend: {e.GetType().Name}", statusCode: 503); }
});
app.Run();
return 0;
public record JobRequest(string Title);
