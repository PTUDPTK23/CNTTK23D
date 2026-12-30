// ===== Bài 8 – PI 8.2: WebApi – cấu hình phân lớp, health check, gọi Backend có timeout + retry, Idempotency-Key =====
// Chạy tay:    dotnet run --project src/WebApi   (cổng 5000). Chạy BackendWorker (cổng 5100) TRƯỚC.
// Chạy Docker: docker compose up -d --build      (xem compose.yaml)
using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Http.Resilience;
using Polly;

// ---- Tự khám sức khỏe cho HEALTHCHECK của Docker (dùng từ Bước O7) ----
// Image aspnet:10.0 KHÔNG có curl, nên Docker gọi: dotnet WebApi.dll --health
// -> chương trình tự hỏi /health của chính nó rồi thoát với mã 0 (khỏe) hoặc 1 (ốm).
if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);

// ---- Cấu hình phân lớp (Mã nguồn 8.2) ----
// Nạp sẵn: appsettings.json -> appsettings.{Environment}.json -> biến môi trường -> đối số dòng lệnh.
// Thêm: biến môi trường có tiền tố DEMO_ (DEMO_RunMode=... -> khóa RunMode).
builder.Configuration.AddEnvironmentVariables("DEMO_");
// Nguồn thêm SAU sẽ thắng. Nạp lại đối số dòng lệnh để nó vẫn có ưu tiên cao nhất.
builder.Configuration.AddCommandLine(args);

var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
var runMode = builder.Configuration["RunMode"] ?? "(khong co)";

// ---- Health check (Mã nguồn 8.8) ----
// /health       = "tiến trình còn sống không?" (Docker dùng cái này)
// /health/ready = "có làm việc được không?"    (kiểm tra thêm: gọi được Backend)
builder.Services.AddHealthChecks()
    .AddCheck<BackendReachableCheck>("backend", tags: ["ready"]);

// ---- HttpClient gọi Backend có timeout + retry (Mã nguồn 8.10, đã chỉnh) ----
ILogger? retryLogger = null;   // gán sau khi Build, dùng trong OnRetry
builder.Services.AddHttpClient("Backend", client =>
{
    client.BaseAddress = new Uri(backendUrl);
    // KHÔNG đặt client.Timeout: nó bao trùm CẢ chuỗi thử lại nên sẽ cắt ngang retry.
    // Thời gian chờ từng lần đặt ở AttemptTimeout bên dưới.
})
.AddStandardResilienceHandler(options =>
{
    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2);         // mỗi lần thử chờ tối đa 2 s
    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(15);   // cả chuỗi thử chờ tối đa 15 s
    options.Retry.MaxRetryAttempts = 3;                               // 1 lần đầu + 3 lần thử lại
    options.Retry.BackoffType = DelayBackoffType.Exponential;         // chờ khoảng 1 s, 2 s, 4 s
    options.Retry.Delay = TimeSpan.FromSeconds(1);
    options.Retry.UseJitter = true;                                   // cộng nhiễu ngẫu nhiên
    options.Retry.OnRetry = args =>
    {
        var reason = args.Outcome.Exception?.GetType().Name
                     ?? $"HTTP {(int)args.Outcome.Result!.StatusCode}";
        retryLogger?.LogWarning("{Tag} Thu lai lan {Attempt} sau {DelayMs} ms. Ly do: {Reason}",
            StudentInfo.Tag, args.AttemptNumber + 1, (int)args.RetryDelay.TotalMilliseconds, reason);
        return ValueTask.CompletedTask;
    };
});

// HttpClient riêng cho kiểm tra sức khỏe: hỏi 1 lần, không thử lại
builder.Services.AddHttpClient("BackendNoRetry", c =>
{
    c.BaseAddress = new Uri(backendUrl);
    c.Timeout = TimeSpan.FromSeconds(2);
});

var app = builder.Build();
retryLogger = app.Logger;
app.Logger.LogInformation("{Tag} WebApi khoi dong. RunMode={RunMode}, BackendUrl={BackendUrl}, May={Machine}",
    StudentInfo.Tag, runMode, backendUrl, Environment.MachineName);

app.MapHealthChecks("/health", new() { Predicate = _ => false });   // chỉ kiểm tra tiến trình
app.MapHealthChecks("/health/ready", new() { Predicate = c => c.Tags.Contains("ready") });

app.MapGet("/", () => $"WebApi (Bai 8) {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");

// Xem cấu hình đang có hiệu lực (để thí nghiệm thứ tự ưu tiên)
app.MapGet("/api/config", () => Results.Ok(new
{
    student = StudentInfo.Mssv,
    runMode,
    backendUrl,
    machine = Environment.MachineName
}));

// GET /api/status: gọi Backend /api/work qua HttpClient có retry, đo thời gian để thấy độ trễ do thử lại
app.MapGet("/api/status", async (IHttpClientFactory factory, CancellationToken ct) =>
{
    var http = factory.CreateClient("Backend");
    var sw = Stopwatch.StartNew();
    try
    {
        var backend = await http.GetFromJsonAsync<BackendWork>("/api/work", ct);
        app.Logger.LogInformation("{Tag} /api/status OK sau {ElapsedMs} ms", StudentInfo.Tag, sw.ElapsedMilliseconds);
        return Results.Ok(new { student = StudentInfo.Mssv, webapi = Environment.MachineName, elapsedMs = sw.ElapsedMilliseconds, backend });
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or Polly.Timeout.TimeoutRejectedException)
    {
        app.Logger.LogError("{Tag} /api/status THAT BAI sau {ElapsedMs} ms: {Error}",
            StudentInfo.Tag, sw.ElapsedMilliseconds, ex.GetType().Name);
        return Results.Problem(
            title: "Backend khong tra loi",
            detail: $"Da thu toi da 4 lan trong {sw.ElapsedMilliseconds} ms. Loi cuoi: {ex.GetType().Name}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

// POST /api/jobs: tạo job rồi chuyển sang Backend, kèm header Idempotency-Key nếu máy khách có gửi.
// Chú ý: bộ chịu lỗi mặc định thử lại MỌI phương thức, kể cả POST (xem phá thử PT1).
var nextJobId = StudentInfo.IdBase;
app.MapPost("/api/jobs", async (CreateJobRequest request, HttpRequest httpRequest, IHttpClientFactory factory, CancellationToken ct) =>
{
    var jobId = Interlocked.Increment(ref nextJobId);
    var key = httpRequest.Headers["Idempotency-Key"].ToString();

    using var message = new HttpRequestMessage(HttpMethod.Post, "/api/tasks")
    {
        Content = JsonContent.Create(new BackendTask(jobId, request.Title))
    };
    if (!string.IsNullOrWhiteSpace(key))
        message.Headers.Add("Idempotency-Key", key);

    var sw = Stopwatch.StartNew();
    try
    {
        var http = factory.CreateClient("Backend");
        using var response = await http.SendAsync(message, ct);
        app.Logger.LogInformation("{Tag} POST /api/jobs job={JobId} key={Key} -> Backend {Status} sau {ElapsedMs} ms",
            StudentInfo.Tag, jobId, string.IsNullOrEmpty(key) ? "(khong co)" : key, (int)response.StatusCode, sw.ElapsedMilliseconds);

        // Thử đủ 4 lần vẫn lỗi: phản hồi lỗi của Backend không có JSON để đọc
        if (!response.IsSuccessStatusCode)
            return Results.Problem(title: "Backend khong tra loi", detail: $"HTTP {(int)response.StatusCode}", statusCode: 503);

        var body = await response.Content.ReadFromJsonAsync<BackendTaskResult>(ct);
        return Results.Json(
            new { student = StudentInfo.Mssv, jobId, idempotencyKey = key, elapsedMs = sw.ElapsedMilliseconds, backend = body },
            statusCode: (int)response.StatusCode);
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or Polly.Timeout.TimeoutRejectedException)
    {
        return Results.Problem(title: "Backend khong tra loi", detail: ex.GetType().Name, statusCode: 503);
    }
});

app.Run();
return 0;

// ---- Hợp đồng dữ liệu giữa WebApi và BackendWorker (khớp nhau qua tên trường JSON) ----
public sealed record CreateJobRequest(string Title);
public sealed record BackendTask(int JobId, string Title);
public sealed record BackendTaskResult(int TaskNo, int JobId, string Title, string Backend, bool Replay);
public sealed record BackendWork(string Student, string Backend, int ProcessId, long Calls, int TasksReceived, int TasksProcessed);

// Kiểm tra "sẵn sàng": gọi /health của Backend 1 lần, không retry
public sealed class BackendReachableCheck(IHttpClientFactory factory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            var r = await factory.CreateClient("BackendNoRetry").GetAsync("/health", ct);
            return r.StatusCode == HttpStatusCode.OK
                ? HealthCheckResult.Healthy("Backend tra loi 200")
                : HealthCheckResult.Unhealthy($"Backend tra {(int)r.StatusCode}");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy($"Khong goi duoc Backend: {ex.GetType().Name}");
        }
    }
}
