// WebApi: nhận yêu cầu của người dùng rồi gọi tiếp BackendWorker qua HTTP (cổng 5000).
using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.Timeout;

// Chế độ tự khám cho HEALTHCHECK của Docker (image aspnet không có curl):
// "dotnet WebApi.dll --health" gọi /health của chính nó, thoát mã 0 (khỏe) hoặc 1 (ốm).
if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);

// Cấu hình phân lớp, nguồn nạp SAU thắng nguồn nạp trước:
// appsettings.json -> appsettings.{Environment}.json -> biến môi trường -> biến DEMO_* -> dòng lệnh.
builder.Configuration.AddEnvironmentVariables("DEMO_");   // DEMO_RunMode -> khóa RunMode
builder.Configuration.AddCommandLine(args);               // nạp lại để dòng lệnh vẫn ưu tiên cao nhất

var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
var runMode = builder.Configuration["RunMode"] ?? "(khong co)";

// /health       = tiến trình còn sống không? (Docker dùng)
// /health/ready = làm được việc không? (gọi được Backend)
builder.Services.AddHealthChecks()
    .AddCheck<BackendReachableCheck>("backend", tags: ["ready"]);

// HttpClient tên "Backend": có timeout từng lần, timeout tổng và thử lại.
// Không đặt client.Timeout vì nó bao trùm cả chuỗi thử lại, sẽ cắt ngang giữa chừng.
ILogger? retryLogger = null;   // gán sau khi Build
builder.Services.AddHttpClient("Backend", client => client.BaseAddress = new Uri(backendUrl))
    .AddStandardResilienceHandler(options =>
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2);         // mỗi lần thử
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(15);   // cả chuỗi
        options.Retry.MaxRetryAttempts = 3;                               // tối đa 1 + 3 lần gọi
        options.Retry.BackoffType = DelayBackoffType.Exponential;         // chờ ~1 s, ~2 s, ~4 s
        options.Retry.Delay = TimeSpan.FromSeconds(1);
        options.Retry.UseJitter = true;                                   // tránh thử lại cùng một lúc
        options.Retry.OnRetry = retry =>
        {
            var reason = retry.Outcome.Exception?.GetType().Name
                         ?? $"HTTP {(int)retry.Outcome.Result!.StatusCode}";
            retryLogger?.LogWarning("{Tag} Thu lai lan {Attempt} sau {DelayMs} ms. Ly do: {Reason}",
                StudentInfo.Tag, retry.AttemptNumber + 1, (int)retry.RetryDelay.TotalMilliseconds, reason);
            return ValueTask.CompletedTask;
        };
    });

// Client riêng cho kiểm tra sức khỏe: hỏi một lần, không thử lại.
builder.Services.AddHttpClient("BackendNoRetry", client =>
{
    client.BaseAddress = new Uri(backendUrl);
    client.Timeout = TimeSpan.FromSeconds(2);
});

var app = builder.Build();
retryLogger = app.Logger;

app.Logger.LogInformation("{Tag} WebApi khoi dong. RunMode={RunMode}, BackendUrl={BackendUrl}, May={Machine}",
    StudentInfo.Tag, runMode, backendUrl, Environment.MachineName);

app.MapHealthChecks("/health", new() { Predicate = _ => false });   // không chạy phép kiểm tra nào
app.MapHealthChecks("/health/ready", new() { Predicate = check => check.Tags.Contains("ready") });

app.MapGet("/", () => $"WebApi (Bai 8) {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");

// Cấu hình đang có hiệu lực.
app.MapGet("/api/config", () => Results.Ok(new
{
    student = StudentInfo.Mssv,
    runMode,
    backendUrl,
    machine = Environment.MachineName
}));

// Gọi Backend và đo thời gian.
app.MapGet("/api/status", async (IHttpClientFactory factory, CancellationToken ct) =>
{
    var http = factory.CreateClient("Backend");
    var sw = Stopwatch.StartNew();
    try
    {
        var backend = await http.GetFromJsonAsync<BackendWork>("/api/work", ct);
        app.Logger.LogInformation("{Tag} /api/status OK sau {ElapsedMs} ms",
            StudentInfo.Tag, sw.ElapsedMilliseconds);
        return Results.Ok(new
        {
            student = StudentInfo.Mssv,
            webapi = Environment.MachineName,
            elapsedMs = sw.ElapsedMilliseconds,
            backend
        });
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or TimeoutRejectedException)
    {
        app.Logger.LogError("{Tag} /api/status THAT BAI sau {ElapsedMs} ms: {Error}",
            StudentInfo.Tag, sw.ElapsedMilliseconds, ex.GetType().Name);
        return Results.Problem(
            title: "Backend khong tra loi",
            detail: $"Da thu toi da 4 lan trong {sw.ElapsedMilliseconds} ms. Loi cuoi: {ex.GetType().Name}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

// Tạo job rồi chuyển sang Backend, kèm Idempotency-Key nếu máy khách có gửi.
// Bộ chịu lỗi thử lại MỌI phương thức, kể cả POST: không có khóa thì có thể tạo trùng (PT1).
var nextJobId = StudentInfo.IdBase;   // 69700 -> job đầu tiên 69701
app.MapPost("/api/jobs", async (
    CreateJobRequest request, HttpRequest httpRequest, IHttpClientFactory factory, CancellationToken ct) =>
{
    var jobId = Interlocked.Increment(ref nextJobId);
    var key = httpRequest.Headers["Idempotency-Key"].ToString();

    using var message = new HttpRequestMessage(HttpMethod.Post, "/api/tasks")
    {
        Content = JsonContent.Create(new BackendTask(jobId, request.Title))
    };
    if (!string.IsNullOrWhiteSpace(key)) message.Headers.Add("Idempotency-Key", key);

    var sw = Stopwatch.StartNew();
    try
    {
        using var response = await factory.CreateClient("Backend").SendAsync(message, ct);

        // Hết lượt thử mà Backend vẫn lỗi thì phản hồi không có thân JSON để đọc.
        if (!response.IsSuccessStatusCode)
            return Results.Problem(
                title: "Backend khong tra loi",
                detail: $"Loi cuoi: HTTP {(int)response.StatusCode}",
                statusCode: StatusCodes.Status503ServiceUnavailable);

        var body = await response.Content.ReadFromJsonAsync<BackendTaskResult>(ct);
        app.Logger.LogInformation("{Tag} POST /api/jobs job={JobId} key={Key} -> Backend {Status} sau {ElapsedMs} ms",
            StudentInfo.Tag, jobId, string.IsNullOrEmpty(key) ? "(khong co)" : key,
            (int)response.StatusCode, sw.ElapsedMilliseconds);

        return Results.Json(new
        {
            student = StudentInfo.Mssv,
            jobId,
            idempotencyKey = key,
            elapsedMs = sw.ElapsedMilliseconds,
            backend = body
        }, statusCode: (int)response.StatusCode);
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or TimeoutRejectedException)
    {
        return Results.Problem(
            title: "Backend khong tra loi",
            detail: ex.GetType().Name,
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();
return 0;

// Dữ liệu Backend trả về; trường Backend chưa gửi thì nhận 0.
public sealed record CreateJobRequest(string Title);
public sealed record BackendTask(int JobId, string Title);
public sealed record BackendTaskResult(int TaskNo, int JobId, string Title, string Backend, bool Replay);
public sealed record BackendWork(
    string Student, string Backend, int ProcessId, long Calls, int TasksReceived, int TasksProcessed);

// Sẵn sàng = gọi /health của Backend được 200.
public sealed class BackendReachableCheck(IHttpClientFactory factory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            var response = await factory.CreateClient("BackendNoRetry").GetAsync("/health", ct);
            return response.StatusCode == HttpStatusCode.OK
                ? HealthCheckResult.Healthy("Backend tra loi 200")
                : HealthCheckResult.Unhealthy($"Backend tra {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy($"Khong goi duoc Backend: {ex.GetType().Name}");
        }
    }
}
