using System.Collections.Concurrent;
using OpsDemo.Shared;

if (args.Contains("--health"))
{
    try
    {
        using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1;
    }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<TaskStore>();
builder.Services.AddSingleton<FaultSwitch>();
builder.Services.AddHostedService<BackgroundTaskService>();
builder.Host.ConfigureHostOptions(options => options.ShutdownTimeout = TimeSpan.FromSeconds(8));

var app = builder.Build();
app.MapHealthChecks("/health");
app.MapGet("/", () => $"BackendWorker (Bài 8) {StudentInfo.Tag} đang chạy trên máy {Environment.MachineName}.");

long calls = 0;
app.MapGet("/api/work", (TaskStore store, FaultSwitch fault, ILogger<Program> log) =>
{
    var n = Interlocked.Increment(ref calls);
    var f = fault.Take();
    log.LogInformation("{Tag} Nhận GET /api/work lần {Calls} (lỗi giả lập: {Fault})", StudentInfo.Tag, n, f.Mode);
    if (f.Mode == "fail") return Results.StatusCode(503);
    if (f.Mode == "slow") Thread.Sleep(f.DelayMs);
    return Results.Ok(new BackendWork(StudentInfo.Mssv, Environment.MachineName,
        Environment.ProcessId, n, store.Count, store.Processed));
});

app.MapPost("/api/tasks", (BackendTask task, HttpRequest request, TaskStore store,
    FaultSwitch fault, ILogger<Program> log) =>
{
    var key = request.Headers["Idempotency-Key"].ToString();
    var f = fault.Take();
    if (f.Mode == "fail") return Results.StatusCode(503);
    if (f.Mode == "slow") Thread.Sleep(f.DelayMs);
    var (result, replay) = store.Add(task, key);
    log.LogInformation("{Tag} POST /api/tasks job={JobId} key={Key} task=#{TaskNo} replay={Replay}",
        StudentInfo.Tag, task.JobId, string.IsNullOrWhiteSpace(key) ? "(không có)" : key, result.TaskNo, replay);
    if (f.Mode == "lose-reply")
    {
        log.LogWarning("{Tag} Đã lưu task #{TaskNo} nhưng giả lập mất phản hồi", StudentInfo.Tag, result.TaskNo);
        return Results.StatusCode(500);
    }
    return replay ? Results.Ok(result with { Replay = true }) : Results.Created($"/api/tasks/{result.TaskNo}", result);
});

app.MapGet("/api/tasks", (TaskStore store) => Results.Ok(new
{
    student = StudentInfo.Mssv,
    count = store.Count,
    done = store.Processed,
    tasks = store.All()
}));

app.MapPost("/admin/fault", (FaultRequest request, FaultSwitch fault, ILogger<Program> log) =>
{
    fault.Set(request.Mode, request.Count, request.DelayMs);
    log.LogWarning("{Tag} BẬT lỗi giả lập: {Mode} x {Count} lần (delay {DelayMs} ms)",
        StudentInfo.Tag, request.Mode, request.Count, request.DelayMs);
    return Results.Ok(new { student = StudentInfo.Mssv, fault = request });
});
app.MapDelete("/admin/fault", (FaultSwitch fault) => { fault.Set("none", 0, 0); return Results.NoContent(); });

app.Run();
return 0;

public sealed record BackendWork(string Student, string Backend, int ProcessId, long Calls, int TasksReceived, int TasksProcessed);
public sealed record BackendTask(int JobId, string Title);
public sealed record BackendTaskResult(int TaskNo, int JobId, string Title, string Backend, bool Replay = false, bool Done = false);
public sealed record FaultRequest(string Mode, int Count = 1, int DelayMs = 3000);

public sealed class TaskStore
{
    private readonly object _gate = new();
    private readonly List<BackendTaskResult> _tasks = [];
    private readonly ConcurrentDictionary<string, BackendTaskResult> _byKey = new();
    private readonly HashSet<int> _done = [];
    public int Count { get { lock (_gate) return _tasks.Count; } }
    public int Processed { get { lock (_gate) return _done.Count; } }

    public (BackendTaskResult Result, bool Replay) Add(BackendTask task, string key)
    {
        if (!string.IsNullOrWhiteSpace(key) && _byKey.TryGetValue(key, out var existing)) return (existing, true);
        lock (_gate)
        {
            if (!string.IsNullOrWhiteSpace(key) && _byKey.TryGetValue(key, out existing)) return (existing, true);
            var result = new BackendTaskResult(_tasks.Count + 1, task.JobId, task.Title, Environment.MachineName);
            _tasks.Add(result);
            if (!string.IsNullOrWhiteSpace(key)) _byKey[key] = result;
            return (result, false);
        }
    }

    public BackendTaskResult[] All()
    {
        lock (_gate) return _tasks.Select(x => x with { Done = _done.Contains(x.TaskNo) }).ToArray();
    }

    public BackendTaskResult[] ProcessPending()
    {
        lock (_gate)
        {
            var pending = _tasks.Where(x => !_done.Contains(x.TaskNo)).ToArray();
            foreach (var task in pending) _done.Add(task.TaskNo);
            return pending;
        }
    }
}

public sealed class FaultSwitch
{
    private readonly object _gate = new();
    private string _mode = "none";
    private int _left;
    private int _delayMs;
    public void Set(string mode, int count, int delayMs)
    {
        lock (_gate) { _mode = mode; _left = count; _delayMs = delayMs; }
    }
    public (string Mode, int DelayMs) Take()
    {
        lock (_gate)
        {
            if (_left <= 0 || _mode == "none") return ("none", 0);
            _left--;
            return (_mode, _delayMs);
        }
    }
}

public sealed class BackgroundTaskService(TaskStore store, IConfiguration config, ILogger<BackgroundTaskService> log)
    : BackgroundService
{
    private int _total;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(config.GetValue("TaskIntervalSeconds", 5));
        log.LogInformation("{Tag} Worker bắt đầu. PID={Pid}, Máy={Machine}", StudentInfo.Tag, Environment.ProcessId, Environment.MachineName);
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await Task.Delay(interval, stoppingToken); }
            catch (OperationCanceledException) { break; }
            var pending = store.ProcessPending();
            if (pending.Length == 0) continue;
            _total += pending.Length;
            log.LogInformation("{Tag} Xử lý {Done} task, tổng {Total} lúc {Time:HH:mm:ss}", StudentInfo.Tag, pending.Length, _total, DateTime.Now);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        var pending = store.ProcessPending();
        _total += pending.Length;
        log.LogInformation("{Tag} Worker đang dừng (SIGTERM)... xử lý nốt {Last} task, tổng {Total}. Tạm biệt!",
            StudentInfo.Tag, pending.Length, _total);
        await base.StopAsync(cancellationToken);
    }
}
