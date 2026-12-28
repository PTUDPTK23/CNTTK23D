if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch (HttpRequestException) { return 1; }
    catch (TaskCanceledException) { return 1; }
}
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<TaskStore>();
builder.Services.AddSingleton<FaultSwitch>();
builder.Services.AddHostedService<DemoWorkerService>();
builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(8));
var app = builder.Build();
app.MapHealthChecks("/health");
app.MapGet("/", () => $"BackendWorker (Bai 8) {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");
long calls = 0;
app.MapGet("/api/work", async (TaskStore store, FaultSwitch fault, ILogger<Program> log) => {
    var n = Interlocked.Increment(ref calls);
    var f = fault.Take();
    log.LogInformation("{Tag} Nhan GET /api/work lan {Calls} ({Fault})", StudentInfo.Tag, n, f.Mode);
    if (f.Mode == "fail") return Results.StatusCode(503);
    if (f.Mode == "slow") await Task.Delay(f.DelayMs);
    return Results.Ok(new { student = StudentInfo.Mssv, backend = Environment.MachineName,
        processId = Environment.ProcessId, calls = n, tasksReceived = store.Count, tasksProcessed = store.Processed });
});
app.MapPost("/api/tasks", async (BackendTask task, HttpRequest request, TaskStore store,
    FaultSwitch fault, ILogger<Program> log) => {
    var key = request.Headers["Idempotency-Key"].ToString();
    var f = fault.Take();
    if (f.Mode == "fail") return Results.StatusCode(503);
    if (f.Mode == "slow") await Task.Delay(f.DelayMs);
    var (result, replay) = store.Add(task, key);
    log.LogInformation("{Tag} Job={JobId} Key={Key} Task={TaskNo} Replay={Replay}",
        StudentInfo.Tag, task.JobId, string.IsNullOrEmpty(key) ? "(khong co)" : key, result.TaskNo, replay);
    if (f.Mode == "lose-reply")
    {
        log.LogWarning("{Tag} Task {TaskNo} da xu ly, gia lap mat phan hoi", StudentInfo.Tag, result.TaskNo);
        return Results.StatusCode(500);
    }
    return replay ? Results.Ok(result) : Results.Created($"/api/tasks/{result.TaskNo}", result);
});
app.MapGet("/api/tasks", (TaskStore store) => Results.Ok(new { student = StudentInfo.Mssv, count = store.Count, tasks = store.All() }));
app.MapPost("/admin/fault", (FaultRequest r, FaultSwitch fault, ILogger<Program> log) => {
    if (r.Mode is not ("fail" or "slow" or "lose-reply" or "none") || r.Count < 0 || r.DelayMs < 0)
        return Results.BadRequest();
    fault.Set(r.Mode, r.Count, r.DelayMs);
    log.LogWarning("{Tag} Bat loi gia lap {Mode} x {Count} (delay {DelayMs} ms)", StudentInfo.Tag, r.Mode, r.Count, r.DelayMs);
    return Results.Ok(new { student = StudentInfo.Mssv, fault = r });
});
app.MapDelete("/admin/fault", (FaultSwitch fault) => { fault.Set("none", 0, 0); return Results.NoContent(); });
app.Run();
return 0;

public sealed record BackendTask(int JobId, string Title);
public sealed record BackendTaskResult(int TaskNo, int JobId, string Title, string Backend, bool Replay);
public sealed record FaultRequest(string Mode, int Count = 1, int DelayMs = 3000);

public sealed class TaskStore
{
    readonly object gate = new();
    readonly Dictionary<string, BackendTaskResult> byKey = new();
    readonly List<(BackendTaskResult Result, bool Done)> tasks = [];
    public int Count { get { lock (gate) return tasks.Count; } }
    public int Processed { get { lock (gate) return tasks.Count(t => t.Done); } }
    public (BackendTaskResult, bool) Add(BackendTask task, string key)
    {
        lock (gate)
        {
            if (key.Length > 0 && byKey.TryGetValue(key, out var previous))
                return (previous with { Replay = true }, true);
            var result = new BackendTaskResult(tasks.Count + 1, task.JobId, task.Title, Environment.MachineName, false);
            tasks.Add((result, false));
            if (key.Length > 0) byKey[key] = result;
            return (result, false);
        }
    }
    public int ProcessPending()
    {
        lock (gate)
        {
            int count = 0;
            for (int i = 0; i < tasks.Count; i++)
                if (!tasks[i].Done) { tasks[i] = (tasks[i].Result, true); count++; }
            return count;
        }
    }
    public object[] All()
    {
        lock (gate) return tasks.Select(t => (object)new { t.Result.TaskNo, t.Result.JobId, t.Result.Title, t.Done }).ToArray();
    }
}

public sealed class FaultSwitch
{
    readonly object gate = new();
    string mode = "none";
    int left, delay;
    public void Set(string value, int count, int delayMs)
    {
        lock (gate) { mode = value; left = count; delay = delayMs; }
    }
    public (string Mode, int DelayMs) Take()
    {
        lock (gate) { if (left <= 0 || mode == "none") return ("none", 0); left--; return (mode, delay); }
    }
}

public sealed class DemoWorkerService(TaskStore store, IConfiguration config, ILogger<DemoWorkerService> log) : BackgroundService
{
    int processed;
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var interval = TimeSpan.FromSeconds(config.GetValue("TaskIntervalSeconds", 5));
        log.LogInformation("{Tag} Worker bat dau. PID={PID}, May={Machine}", StudentInfo.Tag, Environment.ProcessId, Environment.MachineName);
        while (!ct.IsCancellationRequested)
        {
            try { await Task.Delay(interval, ct); } catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            var done = store.ProcessPending();
            processed += done;
            if (done > 0) log.LogInformation("{Tag} Xu ly {Done} task, tong {TaskCount}", StudentInfo.Tag, done, processed);
        }
    }
    public override async Task StopAsync(CancellationToken ct)
    {
        var last = store.ProcessPending();
        processed += last;
        log.LogInformation("{Tag} Worker dang dung (SIGTERM), xu ly not {Last} task, da xu ly {TaskCount} task. Tam biet!", StudentInfo.Tag, last, processed);
        await base.StopAsync(ct);
    }
}
