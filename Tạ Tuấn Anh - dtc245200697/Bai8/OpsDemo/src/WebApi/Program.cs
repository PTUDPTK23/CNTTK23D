// WebApi: nhận yêu cầu của người dùng rồi gọi tiếp BackendWorker qua HTTP (cổng 5000).
using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.Diagnostics.HealthChecks;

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

// HttpClient tên "Backend", địa chỉ gốc lấy từ cấu hình.
builder.Services.AddHttpClient("Backend", client =>
{
    client.BaseAddress = new Uri(backendUrl);
    client.Timeout = TimeSpan.FromSeconds(5);   // tạm thời, bước O9 thay bằng timeout + retry
});

// Client riêng cho kiểm tra sức khỏe: hỏi một lần, không thử lại.
builder.Services.AddHttpClient("BackendNoRetry", client =>
{
    client.BaseAddress = new Uri(backendUrl);
    client.Timeout = TimeSpan.FromSeconds(2);
});

var app = builder.Build();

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
        return Results.Ok(new
        {
            student = StudentInfo.Mssv,
            webapi = Environment.MachineName,
            elapsedMs = sw.ElapsedMilliseconds,
            backend
        });
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        return Results.Problem(
            title: "Backend khong tra loi",
            detail: $"Sau {sw.ElapsedMilliseconds} ms. Loi: {ex.GetType().Name}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();
return 0;

// Dữ liệu Backend trả về; trường Backend chưa gửi thì nhận 0.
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
