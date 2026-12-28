using System.Threading;
using Shared;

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
var app = builder.Build();
long calls = 0;

app.MapHealthChecks("/health");
app.MapGet("/", () => "BackendWorker (Bai 8) " + StudentInfo.Tag);
app.MapGet("/api/work", async (TaskStore store, FaultSwitch fault, ILogger<Program> log, CancellationToken ct) =>
{
    var mode = fault.Take();
    if (mode.Mode == "fail") return Results.StatusCode(503);
    if (mode.Mode == "slow") await Task.Delay(mode.DelayMs, ct);
    if (mode.Mode == "lose-reply") return Results.Problem("Da xu ly nhung gia lap mat phan hoi", statusCode: 500);
    var n = Interlocked.Increment(ref calls);
    log.LogInformation("{Tag} Nhan GET /api/work lan {Calls}", StudentInfo.Tag, n);
    return Results.Ok(new BackendWork(StudentInfo.Mssv, Environment.MachineName, Environment.ProcessId, n, store.Count, store.Processed));
});
app.MapPost("/api/tasks", async (BackendTask task, HttpRequest request, TaskStore store, FaultSwitch fault,
    ILogger<Program> log, CancellationToken ct) =>
{
    var mode = fault.Take();
    if (mode.Mode == "fail") return Results.StatusCode(503);
    if (mode.Mode == "slow") await Task.Delay(mode.DelayMs, ct);
    var key = request.Headers["Idempotency-Key"].ToString();
    var (result, replay) = store.Add(task, key);
    log.LogInformation("{Tag} Nhan POST /api/tasks job={JobId} key={Key} replay={Replay}",
        StudentInfo.Tag, task.JobId, string.IsNullOrEmpty(key) ? "(khong co)" : key, replay);
    if (mode.Mode == "lose-reply")
        return Results.Problem("Da xu ly nhung gia lap mat phan hoi", statusCode: 500);
    return replay ? Results.Ok(result) : Results.Created("/api/tasks/" + result.TaskNo, result);
});
app.MapGet("/api/tasks", (TaskStore store) => Results.Ok(new { student = StudentInfo.Mssv, count = store.Count, tasks = store.All() }));
app.MapPost("/admin/fault", (FaultRequest request, FaultSwitch fault, ILogger<Program> log) =>
{
    var mode = request.Mode is "fail" or "slow" or "lose-reply" ? request.Mode : "none";
    fault.Set(mode, Math.Clamp(request.Count, 0, 100), Math.Clamp(request.DelayMs, 0, 15000));
    log.LogWarning("{Tag} BAT loi gia lap: {Mode} x {Count} lan (delay {DelayMs} ms)", StudentInfo.Tag, mode, request.Count, request.DelayMs);
    return Results.Ok(new { student = StudentInfo.Mssv, mode, count = request.Count, delayMs = request.DelayMs });
});
app.MapDelete("/admin/fault", (FaultSwitch fault) => { fault.Set("none", 0, 0); return Results.NoContent(); });
app.Run();
return 0;

public sealed class TaskStore
{
    private readonly object _gate = new();
    private readonly Dictionary<string, TaskResult> _keys = new(StringComparer.Ordinal);
    private readonly List<TaskResult> _tasks = [];
    public int Count { get { lock (_gate) return _tasks.Count; } }
    public int Processed { get { lock (_gate) return _tasks.Count(t => t.Done); } }
    public (TaskResult Result, bool Replay) Add(BackendTask task, string key)
    {
        lock (_gate)
        {
            if (!string.IsNullOrWhiteSpace(key) && _keys.TryGetValue(key, out var old)) return (old, true);
            var result = new TaskResult(_tasks.Count + 1, task.JobId, task.Title, Environment.MachineName, false);
            _tasks.Add(result);
            if (!string.IsNullOrWhiteSpace(key)) _keys[key] = result;
            return (result, false);
        }
    }
    public int ProcessPending()
    {
        lock (_gate)
        {
            var pending = _tasks.FindAll(t => !t.Done);
            foreach (var old in pending)
            {
                var done = old with { Done = true };
                _tasks[_tasks.FindIndex(t => t.TaskNo == old.TaskNo)] = done;
                foreach (var key in _keys.Where(pair => pair.Value.TaskNo == old.TaskNo).Select(pair => pair.Key).ToArray())
                    _keys[key] = done;
            }
            return pending.Count;
        }
    }
    public TaskResult[] All() { lock (_gate) return _tasks.ToArray(); }
}
public sealed class FaultSwitch
{
    private readonly object _gate = new();
    private string _mode = "none";
    private int _left;
    private int _delayMs;
    public void Set(string mode, int count, int delayMs) { lock (_gate) { _mode = mode; _left = count; _delayMs = delayMs; } }
    public (string Mode, int DelayMs) Take()
    {
        lock (_gate) { if (_left <= 0) return ("none", 0); _left--; return (_mode, _delayMs); }
    }
}
public sealed class DemoWorkerService(TaskStore store, IConfiguration config, ILogger<DemoWorkerService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var seconds = Math.Clamp(config.GetValue("TaskIntervalSeconds", 5), 1, 60);
        log.LogInformation("{Tag} Worker bat dau. PID={Pid}, May={Machine}", StudentInfo.Tag, Environment.ProcessId, Environment.MachineName);
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await Task.Delay(TimeSpan.FromSeconds(seconds), stoppingToken); }
            catch (OperationCanceledException) { break; }
            var done = store.ProcessPending();
            if (done > 0) log.LogInformation("{Tag} Xu ly {Done} task", StudentInfo.Tag, done);
        }
    }
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        var pending = store.ProcessPending();
        if (pending > 0) log.LogInformation("{Tag} Worker dang dung (SIGTERM)... xu ly not {Last} task, da xu ly {Total} task. Tam biet!", StudentInfo.Tag, pending, store.Processed);
        await base.StopAsync(cancellationToken);
    }
}
