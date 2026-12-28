// ===== Bài 8 – BackendWorker, Bước O5: thêm health check =====
// Chạy: dotnet run --project src/BackendWorker (cổng 5100)
// ---- Vùng 0: chế độ "tự khám" cho HEALTHCHECK của Docker ----
// Image aspnet:10.0 KHÔNG có curl nên Docker gọi: dotnet BackendWorker.dll --health
// -> chương trình tự hỏi /health của chính nó rồi thoát với mã 0 (khỏe) hoặc 1 (ốm).
if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");

app.MapGet("/", () => $"BackendWorker (Bai 8) {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");

// Đếm số lần được gọi để thấy mỗi yêu cầu (và sau này: mỗi lần THỬ LẠI) đến Backend
long calls = 0;
app.MapGet("/api/work", (ILogger<Program> log) =>
{
    var n = Interlocked.Increment(ref calls);
    log.LogInformation("{Tag} Nhan GET /api/work lan {Calls}", StudentInfo.Tag, n);

    return Results.Ok(new
    {
        student = StudentInfo.Mssv,
        backend = Environment.MachineName,
        processId = Environment.ProcessId,
        calls = n
    });
});

app.Run();
return 0;
