using System.Diagnostics;
using System.Net.Http.Json;
using OpsDemo.Shared;

if (args.Contains("--health"))
{
    try { using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) }; return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["Urls"] ?? "http://+:8080");
builder.Logging.AddJsonConsole();
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
builder.Services.AddHttpClient("backend", c => c.BaseAddress = new Uri(backendUrl));
var app = builder.Build();
app.MapGet("/", () => new { service = "WebApi", student = StudentInfo.Mssv, machine = Environment.MachineName });
app.MapGet("/health", () => Results.Text("Healthy"));
app.MapGet("/health/ready", async (IHttpClientFactory factory) =>
{
    try { var response = await factory.CreateClient("backend").GetAsync("/health"); return response.IsSuccessStatusCode ? Results.Text("Healthy") : Results.StatusCode(503); }
    catch { return Results.StatusCode(503); }
});
app.MapGet("/api/config", (IConfiguration config) => Results.Ok(new { runMode = config["DEMO_RunMode"] ?? "appsettings.json", backendUrl, student = StudentInfo.Mssv }));
app.MapGet("/api/status", async (IHttpClientFactory factory, ILoggerFactory loggerFactory, CancellationToken ct) =>
{
    var started = Stopwatch.StartNew();
    var logger = loggerFactory.CreateLogger("WebApi.Retry");
    var client = factory.CreateClient("backend");
    var delays = new[] { 500, 1000, 2000 };
    for (var attempt = 0; attempt <= 3; attempt++)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        try
        {
            using var response = await client.GetAsync("/api/work", timeout.Token);
            if (response.IsSuccessStatusCode)
            {
                var payload = await response.Content.ReadFromJsonAsync<BackendStatus>(ct);
                return Results.Ok(new { payload?.status, payload?.student, payload?.machine, elapsedMs = started.ElapsedMilliseconds });
            }
            if ((int)response.StatusCode < 500) return Results.StatusCode((int)response.StatusCode);
            if (attempt == 3) return Results.Problem("Backend khong tra loi", statusCode: 503);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { if (attempt == 3) return Results.Problem("Backend timeout", statusCode: 503); }
        catch (HttpRequestException) { if (attempt == 3) return Results.Problem("Backend khong tra loi", statusCode: 503); }
        var wait = delays[attempt] + Random.Shared.Next(-100, 101);
        logger.LogWarning("Thu lai lan {Attempt} sau {DelayMs} ms [{Student}]", attempt + 1, wait, StudentInfo.Mssv);
        await Task.Delay(wait, ct);
    }
    return Results.StatusCode(503);
});
app.MapPost("/api/jobs", async (JobRequest request, HttpContext context, IHttpClientFactory factory, ILoggerFactory logs) =>
{
    if (string.IsNullOrWhiteSpace(request.Title)) return Results.BadRequest(new { error = "title is required" });
    var client = factory.CreateClient("backend");
    for (var attempt = 0; attempt <= 3; attempt++)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "/api/jobs") { Content = JsonContent.Create(request) };
        if (context.Request.Headers.TryGetValue("Idempotency-Key", out var key)) message.Headers.TryAddWithoutValidation("Idempotency-Key", key.ToString());
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        try
        {
            using var response = await client.SendAsync(message, timeout.Token);
            var body = await response.Content.ReadAsStringAsync(timeout.Token);
            if (response.IsSuccessStatusCode) return Results.Content(body, "application/json");
            if ((int)response.StatusCode < 500 || attempt == 3) return Results.Problem("Backend khong tra loi", statusCode: 503);
        }
        catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException) { if (attempt == 3) return Results.Problem("Backend khong tra loi", statusCode: 503); }
        var delay = new[] { 500, 1000, 2000 }[attempt] + Random.Shared.Next(-100, 101);
        logs.CreateLogger("WebApi.Retry").LogWarning("Thu lai lan {Attempt} sau {DelayMs} ms [{Student}]", attempt + 1, delay, StudentInfo.Mssv);
        await Task.Delay(delay, context.RequestAborted);
    }
    return Results.StatusCode(503);
});
app.Run();
return 0;

record JobRequest(long JobId, string Title);
record BackendStatus(string status, string student, string machine);
