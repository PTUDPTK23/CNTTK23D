// BackendWorker: API nhỏ cho WebApi gọi + dịch vụ nền xử lý task định kỳ (cổng 5100).
// Công tắc lỗi /admin/fault mô phỏng ba dạng lỗi:
//   fail       : trả 503, KHÔNG xử lý (bỏ sót khi nhận)
//   slow       : trả lời trễ (lỗi thời gian)
//   lose-reply : xử lý XONG rồi mới trả 500 (bỏ sót khi gửi)
using System.Collections.Concurrent;

// Chế độ tự khám cho HEALTHCHECK của Docker (image aspnet không có curl):
// "dotnet BackendWorker.dll --health" gọi /health của chính nó, thoát mã 0 (khỏe) hoặc 1 (ốm).
if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddSingleton<TaskStore>();
builder.Services.AddSingleton<FaultSwitch>();
builder.Services.AddHostedService<DemoWorkerService>();

// docker stop chờ 10 giây rồi mới SIGKILL, nên .NET phải dừng xong trước đó.
builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = TimeSpan.FromSeconds(8));

var app = builder.Build();

app.MapHealthChecks("/health");

app.MapGet("/", () => $"BackendWorker (Bai 8) {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");

// ---- API nghiệp vụ, đi qua công tắc lỗi ----

// Đếm số lần được gọi: mỗi lần THỬ LẠI cũng tính là một lần gọi.
long calls = 0;
app.MapGet("/api/work", async (TaskStore store, FaultSwitch faultSwitch, ILogger<Program> log) =>
{
    var n = Interlocked.Increment(ref calls);
    var fault = faultSwitch.Take();
    log.LogInformation("{Tag} Nhan GET /api/work lan {Calls} (loi gia lap: {Fault})", StudentInfo.Tag, n, fault.Mode);

    if (fault.Mode == "fail") return Results.StatusCode(503);
    if (fault.Mode == "slow") await Task.Delay(fault.DelayMs);

    return Results.Ok(new
    {
        student = StudentInfo.Mssv,
        backend = Environment.MachineName,
        processId = Environment.ProcessId,
        calls = n,
        tasksReceived = store.Count,
        tasksProcessed = store.Processed
    });
});

app.MapPost("/api/tasks", async (
    BackendTask task, HttpRequest request, TaskStore store, FaultSwitch faultSwitch, ILogger<Program> log) =>
{
    var key = request.Headers["Idempotency-Key"].ToString();
    var fault = faultSwitch.Take();

    if (fault.Mode == "fail") return Results.StatusCode(503);
    if (fault.Mode == "slow") await Task.Delay(fault.DelayMs);

    // Lũy đẳng: khóa đã gặp thì trả lại kết quả cũ, KHÔNG tạo task mới.
    var (result, replay) = store.Add(task, key);
    log.LogInformation("{Tag} Nhan POST /api/tasks job={JobId} key={Key} -> task #{TaskNo}{Replay}",
        StudentInfo.Tag, task.JobId, string.IsNullOrEmpty(key) ? "(khong co)" : key, result.TaskNo,
        replay ? " (TRUNG KHOA - tra lai ket qua cu)" : "");

    if (fault.Mode == "lose-reply")
    {
        log.LogWarning("{Tag} Da xu ly task #{TaskNo} nhung GIA LAP MAT PHAN HOI (tra 500)",
            StudentInfo.Tag, result.TaskNo);
        return Results.StatusCode(500);
    }

    return replay ? Results.Ok(result) : Results.Created($"/api/tasks/{result.TaskNo}", result);
});

app.MapGet("/api/tasks", (TaskStore store) =>
    Results.Ok(new { student = StudentInfo.Mssv, count = store.Count, tasks = store.All() }));

// ---- Bật/tắt lỗi giả lập (chỉ để học) ----

app.MapPost("/admin/fault", (FaultRequest request, FaultSwitch faultSwitch, ILogger<Program> log) =>
{
    faultSwitch.Set(request.Mode, request.Count, request.DelayMs);
    log.LogWarning("{Tag} BAT loi gia lap: {Mode} x {Count} lan (delay {DelayMs} ms)",
        StudentInfo.Tag, request.Mode, request.Count, request.DelayMs);
    return Results.Ok(new { student = StudentInfo.Mssv, fault = request });
});

app.MapDelete("/admin/fault", (FaultSwitch faultSwitch) =>
{
    faultSwitch.Set("none", 0, 0);
    return Results.NoContent();
});

app.Run();
return 0;

// Dịch vụ nền: định kỳ xử lý task, log có cấu trúc, dừng êm.
public sealed class DemoWorkerService(TaskStore store, IConfiguration config, ILogger<DemoWorkerService> logger)
    : BackgroundService
{
    private int _taskCount;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var interval = TimeSpan.FromSeconds(config.GetValue("TaskIntervalSeconds", 5));
        logger.LogInformation("{Tag} Worker bat dau. PID={PID}, May={Machine}",
            StudentInfo.Tag, Environment.ProcessId, Environment.MachineName);

        while (!ct.IsCancellationRequested)
        {
            try { await Task.Delay(interval, ct); }
            catch (OperationCanceledException) { break; }

            var done = store.ProcessPending();
            _taskCount += done;
            if (done > 0)
                logger.LogInformation("{Tag} Xu ly {Done} task, tong {TaskCount} luc {Time:HH:mm:ss}",
                    StudentInfo.Tag, done, _taskCount, DateTime.Now);
        }
    }

    // docker stop -> SIGTERM -> StopAsync: làm nốt việc và ghi log trước khi thoát.
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        var last = store.ProcessPending();
        _taskCount += last;
        logger.LogInformation(
            "{Tag} Worker dang dung (SIGTERM)... xu ly not {Last} task, da xu ly {TaskCount} task. Tam biet!",
            StudentInfo.Tag, last, _taskCount);
        await base.StopAsync(cancellationToken);
    }
}

public sealed record BackendTask(int JobId, string Title);
public sealed record BackendTaskResult(int TaskNo, int JobId, string Title, string Backend, bool Replay);
public sealed record FaultRequest(string Mode, int Count = 1, int DelayMs = 3000);

// Kho task trong bộ nhớ, kèm bảng khóa Idempotency-Key đã gặp.
public sealed class TaskStore
{
    private readonly ConcurrentDictionary<string, BackendTaskResult> _byKey = new();
    private readonly List<(BackendTaskResult Result, bool Done)> _tasks = [];
    private readonly Lock _lock = new();

    public int Count { get { lock (_lock) return _tasks.Count; } }
    public int Processed { get { lock (_lock) return _tasks.Count(t => t.Done); } }

    public (BackendTaskResult Result, bool Replay) Add(BackendTask task, string key)
    {
        lock (_lock)
        {
            if (!string.IsNullOrEmpty(key) && _byKey.TryGetValue(key, out var old))
                return (old with { Replay = true }, true);

            var result = new BackendTaskResult(
                _tasks.Count + 1, task.JobId, task.Title, Environment.MachineName, Replay: false);
            _tasks.Add((result, false));
            if (!string.IsNullOrEmpty(key)) _byKey[key] = result;
            return (result, false);
        }
    }

    public int ProcessPending()
    {
        lock (_lock)
        {
            var n = 0;
            for (var i = 0; i < _tasks.Count; i++)
            {
                if (_tasks[i].Done) continue;
                _tasks[i] = (_tasks[i].Result, true);
                n++;
            }
            return n;
        }
    }

    public object[] All()
    {
        lock (_lock)
            return _tasks.Select(t => (object)new { t.Result.TaskNo, t.Result.JobId, t.Result.Title, t.Done }).ToArray();
    }
}

// Mỗi yêu cầu lấy một "lượt lỗi"; hết lượt thì chạy bình thường.
public sealed class FaultSwitch
{
    private readonly Lock _lock = new();
    private string _mode = "none";
    private int _left;
    private int _delayMs;

    public void Set(string mode, int count, int delayMs)
    {
        lock (_lock) { _mode = mode; _left = count; _delayMs = delayMs; }
    }

    public (string Mode, int DelayMs) Take()
    {
        lock (_lock)
        {
            if (_left <= 0 || _mode == "none") return ("none", 0);
            _left--;
            return (_mode, _delayMs);
        }
    }
}
