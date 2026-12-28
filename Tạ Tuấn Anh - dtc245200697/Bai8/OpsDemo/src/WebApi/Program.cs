// WebApi: nhận yêu cầu của người dùng rồi gọi tiếp BackendWorker qua HTTP (cổng 5000).
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình phân lớp, nguồn nạp SAU thắng nguồn nạp trước:
// appsettings.json -> appsettings.{Environment}.json -> biến môi trường -> biến DEMO_* -> dòng lệnh.
builder.Configuration.AddEnvironmentVariables("DEMO_");   // DEMO_RunMode -> khóa RunMode
builder.Configuration.AddCommandLine(args);               // nạp lại để dòng lệnh vẫn ưu tiên cao nhất

var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
var runMode = builder.Configuration["RunMode"] ?? "(khong co)";

// HttpClient tên "Backend", địa chỉ gốc lấy từ cấu hình.
builder.Services.AddHttpClient("Backend", client =>
{
    client.BaseAddress = new Uri(backendUrl);
    client.Timeout = TimeSpan.FromSeconds(5);   // tạm thời, bước O9 thay bằng timeout + retry
});

var app = builder.Build();

app.Logger.LogInformation("{Tag} WebApi khoi dong. RunMode={RunMode}, BackendUrl={BackendUrl}, May={Machine}",
    StudentInfo.Tag, runMode, backendUrl, Environment.MachineName);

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

// Dữ liệu Backend trả về; trường Backend chưa gửi thì nhận 0.
public sealed record BackendWork(
    string Student, string Backend, int ProcessId, long Calls, int TasksReceived, int TasksProcessed);
