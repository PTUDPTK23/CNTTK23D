// Bai 8 - Buoc O2: BackendWorker API tren cong 5100.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => $"BackendWorker (Bai 8) {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");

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
