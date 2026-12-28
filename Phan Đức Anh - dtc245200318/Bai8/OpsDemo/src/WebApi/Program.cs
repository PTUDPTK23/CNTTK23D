using System.Diagnostics;
using System.Net.Http.Json;
using Shared;
using WebApi;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Configuration.AddEnvironmentVariables("DEMO_");
builder.Configuration.AddCommandLine(args);
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
var runMode = builder.Configuration["RunMode"] ?? "appsettings.json";
builder.Services.AddTransient<RetryHandler>();
builder.Services.AddHttpClient("Backend", client =>
{
    client.BaseAddress = new Uri(backendUrl);
    client.Timeout = TimeSpan.FromSeconds(15);
}).AddHttpMessageHandler<RetryHandler>();
builder.Services.AddHttpClient("BackendNoRetry", client =>
{
    client.BaseAddress = new Uri(backendUrl);
    client.Timeout = TimeSpan.FromSeconds(2);
});
var app = builder.Build();
app.MapHealthChecks("/health");
app.MapGet("/health/ready", async (IHttpClientFactory factory, CancellationToken ct) =>
{
    try
    {
        var response = await factory.CreateClient("BackendNoRetry").GetAsync("/health", ct);
        return response.IsSuccessStatusCode ? Results.Ok("Healthy") : Results.StatusCode(503);
    }
    catch { return Results.StatusCode(503); }
});
app.MapGet("/", () => "WebApi (Bai 8) " + StudentInfo.Tag + " dang chay tren may " + Environment.MachineName + ".");
app.Logger.LogInformation("{Tag} WebApi khoi dong. RunMode={RunMode}, BackendUrl={BackendUrl}, May={Machine}",
    StudentInfo.Tag, runMode, backendUrl, Environment.MachineName);
app.MapGet("/api/config", () => Results.Ok(new { student = StudentInfo.Mssv, runMode, backendUrl, machine = Environment.MachineName }));
app.MapGet("/api/status", async (IHttpClientFactory factory, CancellationToken ct) =>
{
    var sw = Stopwatch.StartNew();
    try
    {
        var backend = await factory.CreateClient("Backend").GetFromJsonAsync<BackendWork>("/api/work", ct);
        return Results.Ok(new { student = StudentInfo.Mssv, webapi = Environment.MachineName, elapsedMs = sw.ElapsedMilliseconds, backend });
    }
    catch (Exception ex)
    {
        app.Logger.LogError("{Tag} /api/status THAT BAI sau {ElapsedMs} ms: {Error}", StudentInfo.Tag, sw.ElapsedMilliseconds, ex.GetType().Name);
        return Results.Problem(title: "Backend khong tra loi",
            detail: "Da thu toi da 4 lan trong " + sw.ElapsedMilliseconds + " ms. Loi cuoi: " + ex.GetType().Name,
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});
var nextJobId = StudentInfo.IdBase;
app.MapPost("/api/jobs", async (CreateJobRequest request, HttpRequest req, IHttpClientFactory factory, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Title)) return Results.BadRequest(new { error = "title is required" });
    var jobId = Interlocked.Increment(ref nextJobId);
    using var message = new HttpRequestMessage(HttpMethod.Post, "/api/tasks")
    {
        Content = JsonContent.Create(new BackendTask(jobId, request.Title.Trim(), StudentInfo.Mssv))
    };
    var key = req.Headers["Idempotency-Key"].ToString();
    if (!string.IsNullOrWhiteSpace(key)) message.Headers.TryAddWithoutValidation("Idempotency-Key", key);
    try
    {
        using var response = await factory.CreateClient("Backend").SendAsync(message, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            return Results.Problem(title: "Backend khong tra loi", detail: body, statusCode: 503);
        return Results.Json(new { student = StudentInfo.Mssv, jobId, idempotencyKey = key, backend = body },
            statusCode: (int)response.StatusCode);
    }
    catch (Exception ex) { return Results.Problem(title: "Backend khong tra loi", detail: ex.GetType().Name, statusCode: 503); }
});
app.MapPost("/admin/fault", async (FaultRequest request, IHttpClientFactory factory, CancellationToken ct) =>
{
    try
    {
        using var response = await factory.CreateClient("BackendNoRetry").PostAsJsonAsync("/admin/fault", request, ct);
        return Results.Content(await response.Content.ReadAsStringAsync(ct), "application/json", statusCode: (int)response.StatusCode);
    }
    catch (Exception ex) { return Results.Problem(ex.GetType().Name, statusCode: 503); }
});
app.MapDelete("/admin/fault", async (IHttpClientFactory factory, CancellationToken ct) =>
{
    try { using var response = await factory.CreateClient("BackendNoRetry").DeleteAsync("/admin/fault", ct); return Results.StatusCode((int)response.StatusCode); }
    catch { return Results.StatusCode(503); }
});
app.Run();
return 0;
