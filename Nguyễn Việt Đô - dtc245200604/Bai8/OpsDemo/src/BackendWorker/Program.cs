if (args.Contains("--health")) return await HealthProbe.RunAsync();
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<TaskStore>();
builder.Services.AddSingleton<FaultSwitch>();
builder.Services.AddHostedService<DemoWorkerService>();
builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(8));
var app = builder.Build();
app.MapHealthChecks("/health");

app.MapGet("/", () => $"BackendWorker {StudentInfo.Tag} - {Environment.MachineName}");

long calls = 0;
app.MapGet("/api/work", async (TaskStore store, FaultSwitch fault, ILogger<Program> log, CancellationToken ct) =>
{
    var n = Interlocked.Increment(ref calls);
    var (mode, delayMs) = fault.Take();
    log.LogInformation("{Tag} Nhan GET /api/work lan {Calls} (loi gia lap: {Fault})", StudentInfo.Tag, n, mode);
    if (mode == "fail") return Results.StatusCode(503);
    if (mode == "slow") await Task.Delay(delayMs, ct);
    var (received, processed) = store.Counts();
    return Results.Ok(new
    {
        student = StudentInfo.Mssv,
        backend = Environment.MachineName,
        processId = Environment.ProcessId,
        calls = n,
        tasksReceived = received,
        tasksProcessed = processed
    });
});

app.MapPost("/api/tasks", async (BackendTask task, HttpRequest req, TaskStore store, FaultSwitch fault,
    ILogger<Program> log, CancellationToken ct) =>
{
    if (task.JobId <= 0 || string.IsNullOrWhiteSpace(task.Title)) return Results.BadRequest();
    var key = req.Headers["Idempotency-Key"].ToString();
    var (mode, delayMs) = fault.Take();
    if (mode == "fail") return Results.StatusCode(503);
    if (mode == "slow") await Task.Delay(delayMs, ct);

    var result = store.Add(task, key);
    log.LogInformation("{Tag} Nhan POST /api/tasks job={JobId} key={Key} -> task #{TaskNo}; replay={Replay}",
        StudentInfo.Tag, result.JobId, string.IsNullOrWhiteSpace(key) ? "(khong co)" : key, result.TaskNo, result.Replay);
    if (mode == "lose-reply")
    {
        log.LogWarning("{Tag} Da tao task #{TaskNo} nhung GIA LAP MAT PHAN HOI (tra 500)", StudentInfo.Tag, result.TaskNo);
        return Results.StatusCode(500);
    }
    return result.Replay ? Results.Ok(result) : Results.Created($"/api/tasks/{result.TaskNo}", result);
});

app.MapGet("/api/tasks", (TaskStore store) =>
{
    var tasks = store.All();
    return Results.Ok(new { student = StudentInfo.Mssv, count = tasks.Length, tasks });
});

app.MapPost("/admin/fault", (FaultRequest request, FaultSwitch fault, ILogger<Program> log) =>
{
    if (request.Mode is not ("fail" or "slow" or "lose-reply") || request.Count < 1 || request.DelayMs < 0)
        return Results.BadRequest();
    fault.Set(request);
    log.LogWarning("{Tag} BAT loi gia lap: {Mode} x {Count} lan (delay {DelayMs} ms)",
        StudentInfo.Tag, request.Mode, request.Count, request.DelayMs);
    return Results.Ok(new { student = StudentInfo.Mssv, fault = request });
});

app.MapDelete("/admin/fault", (FaultSwitch fault) =>
{
    fault.Set(new("none", 0, 0));
    return Results.NoContent();
});

app.Run();
return 0;

public sealed record BackendTask(int JobId, string Title);
public sealed record BackendTaskResult(int TaskNo, int JobId, string Title, string Backend, bool Replay);
public sealed record FaultRequest(string Mode, int Count = 1, int DelayMs = 3000);

public sealed class FaultSwitch
{
    private readonly Lock gate = new();
    private FaultRequest fault = new("none", 0, 0);
    private int left;

    public void Set(FaultRequest request)
    {
        lock (gate)
        {
            fault = request;
            left = request.Count;
        }
    }

    public (string Mode, int DelayMs) Take()
    {
        lock (gate)
        {
            if (left == 0) return ("none", 0);
            left--;
            return (fault.Mode, fault.DelayMs);
        }
    }
}

public sealed class TaskStore
{
    private readonly Lock gate = new();
    private readonly List<BackendTaskResult> tasks = [];
    private readonly Dictionary<string, BackendTaskResult> byKey = new();
    private int processed;

    public (int Received, int Processed) Counts()
    {
        lock (gate) return (tasks.Count, processed);
    }

    public BackendTaskResult Add(BackendTask task, string key)
    {
        lock (gate)
        {
            var keyed = !string.IsNullOrWhiteSpace(key);
            if (keyed && byKey.TryGetValue(key, out var old)) return old with { Replay = true };
            var result = new BackendTaskResult(tasks.Count + 1, task.JobId, task.Title, Environment.MachineName, false);
            tasks.Add(result);
            if (keyed) byKey.Add(key, result);
            return result;
        }
    }

    public (int Done, int Total) ProcessPending()
    {
        lock (gate)
        {
            int done = tasks.Count - processed;
            processed = tasks.Count;
            return (done, processed);
        }
    }

    public object[] All()
    {
        lock (gate)
            return tasks.Select(t => new { t.TaskNo, t.JobId, t.Title, done = t.TaskNo <= processed }).ToArray();
    }
}

public sealed class DemoWorkerService(TaskStore store, IConfiguration config, ILogger<DemoWorkerService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(config.GetValue("TaskIntervalSeconds", 5)));
        log.LogInformation("{Tag} Worker bat dau. PID={PID}, May={Machine}",
            StudentInfo.Tag, Environment.ProcessId, Environment.MachineName);
        while (await timer.WaitForNextTickAsync(ct))
        {
            var (done, total) = store.ProcessPending();
            if (done > 0)
                log.LogInformation("{Tag} Xu ly {Done} task, tong {TaskCount} luc {Time:HH:mm:ss}",
                    StudentInfo.Tag, done, total, DateTime.Now);
        }
    }

    public override async Task StopAsync(CancellationToken ct)
    {
        await base.StopAsync(ct);
        var (last, total) = store.ProcessPending();
        log.LogInformation("{Tag} Worker dang dung (SIGTERM)... xu ly not {Last} task, da xu ly {TaskCount} task. Tam biet!",
            StudentInfo.Tag, last, total);
    }
}
