// ===== Bài 8 – BackendWorker: API nhỏ để WebApi gọi + dịch vụ nền xử lý task =====
// Chạy tay: dotnet run --project src/BackendWorker (cổng 5100)
var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.MapGet("/", () => $"BackendWorker (Bai 8) {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");

// Đếm số lần được gọi để thấy mỗi lần thử lại cũng là một lần gọi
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
