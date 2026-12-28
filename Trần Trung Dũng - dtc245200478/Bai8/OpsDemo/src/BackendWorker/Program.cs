if (args.Contains("--health")) { Environment.ExitCode = await HealthProbe.RunAsync(); return; }

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<TaskStore>();
builder.Services.AddHostedService<DemoWorker>();
var app = builder.Build();
app.MapHealthChecks("/health");
var student = StudentInfo.Mssv;
int calls = 0;
var gate = new object();
var fault = new Fault("none", 0);

Fault TakeFault(bool posting)
{
    lock (gate)
    {
        if (fault.Count == 0 || (fault.Mode == "lose-reply") != posting)
            return new("none", 0);
        var current = fault;
        fault = fault with { Count = fault.Count - 1 };
        return current;
    }
}

app.MapPost("/admin/fault", (Fault next) =>
{
    if (next.Mode is not ("none" or "fail" or "slow" or "lose-reply")
        || next.Count < 0 || next.DelayMs is < 0 or > 30000)
        return Results.BadRequest(new { student, error = "Invalid fault" });
    lock (gate) fault = next;
    return Results.Ok(new { student, fault = next });
});
app.MapGet("/api/work", async (TaskStore store, CancellationToken ct) =>
{
    var current = TakeFault(false);
    var call = Interlocked.Increment(ref calls);
    app.Logger.LogInformation("{Tag} GET /api/work lan {Call} ({Mode})", StudentInfo.Tag, call, current.Mode);
    if (current.Mode == "fail") return Results.Json(new { student, error = "fail" }, statusCode: 503);
    if (current.Mode == "slow") await Task.Delay(current.DelayMs, ct);
    return Results.Ok(new { student, backend = Environment.MachineName, processId = Environment.ProcessId,
        calls = call, tasksReceived = store.Snapshot().Length });
});
app.MapPost("/api/tasks", (Job job, HttpRequest request, TaskStore store) =>
{
    var key = request.Headers["Idempotency-Key"].ToString();
    var (task, replay) = store.Add(job, key);
    app.Logger.LogInformation("{Tag} POST /api/tasks job={JobId} key={Key} -> task #{TaskNo} {Result}",
        StudentInfo.Tag, job.JobId, key.Length == 0 ? "(khong co)" : key, task.TaskNo,
        replay ? "TRUNG KHOA - tra lai ket qua cu" : "NEW");
    if (TakeFault(true).Mode == "lose-reply")
    {
        app.Logger.LogWarning("{Tag} Da luu task #{TaskNo}, GIA LAP MAT PHAN HOI", StudentInfo.Tag, task.TaskNo);
        return Results.Json(new { student, error = "lose-reply" }, statusCode: 500);
    }
    return Results.Json(new { student, task, replay }, statusCode: 201);
});
app.MapGet("/api/tasks", (TaskStore store) =>
{
    var tasks = store.Snapshot();
    return new { student, count = tasks.Length, tasks };
});
app.Run();

record Fault(string Mode, int Count, int DelayMs = 3000);
record Job(int JobId);
record WorkItem(int TaskNo, int JobId);

sealed class TaskStore
{
    private readonly List<WorkItem> tasks = [];
    private readonly Dictionary<string, WorkItem> byKey = [];
    private int processed;

    public (WorkItem, bool) Add(Job job, string key)
    {
        // Kiểm tra khóa và tạo task trong cùng vùng khóa để hai POST đồng thời không tạo trùng.
        lock (tasks)
        {
            if (byKey.TryGetValue(key, out var previous)) return (previous, true);
            var item = new WorkItem(tasks.Count + 1, job.JobId);
            tasks.Add(item);
            if (!string.IsNullOrWhiteSpace(key)) byKey.Add(key, item);
            return (item, false);
        }
    }

    public WorkItem[] Snapshot() { lock (tasks) return tasks.ToArray(); }
    public int ProcessPending()
    {
        lock (tasks)
        {
            var n = tasks.Count - processed;
            processed = tasks.Count;
            return n;
        }
    }
}

sealed class DemoWorker(TaskStore store, ILogger<DemoWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        logger.LogInformation("{Tag} BackendWorker PID={PID}", StudentInfo.Tag, Environment.ProcessId);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(ct))
        {
            var n = store.ProcessPending();
            if (n > 0) logger.LogInformation("{Tag} Xu ly {Count} task", StudentInfo.Tag, n);
        }
    }

    public override async Task StopAsync(CancellationToken ct)
    {
        await base.StopAsync(ct);
        logger.LogInformation("{Tag} SIGTERM: xu ly not {Count} task", StudentInfo.Tag, store.ProcessPending());
    }
}
