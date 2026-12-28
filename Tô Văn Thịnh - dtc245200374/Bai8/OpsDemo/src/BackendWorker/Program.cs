if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<WorkStore>();
builder.Services.AddSingleton<FaultSwitch>();
builder.Services.AddHostedService<DemoWorker>();
builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(8));
var app = builder.Build();
app.MapHealthChecks("/health");
app.MapGet("/", () => $"BackendWorker {StudentInfo.Tag} {Environment.MachineName}");
long calls = 0;
app.MapGet("/api/work", async (WorkStore store, FaultSwitch faults, ILogger<Program> log) =>
{
    var n = Interlocked.Increment(ref calls);
    var fault = faults.Take();
    log.LogInformation("{Tag} Nhan GET lan {Calls}, fault={Fault}", StudentInfo.Tag, n, fault.Mode);
    if (fault.Mode == "fail") return Results.StatusCode(503);
    if (fault.Mode == "slow") await Task.Delay(fault.DelayMs);
    return Results.Ok(new { student = StudentInfo.Mssv, backend = Environment.MachineName,
        processId = Environment.ProcessId, calls = n, tasksReceived = store.Count, tasksProcessed = store.Processed });
});
app.MapPost("/api/tasks", async (BackendTask task, HttpRequest request, WorkStore store, FaultSwitch faults) =>
{
    var fault = faults.Take();
    if (fault.Mode == "fail") return Results.StatusCode(503);
    if (fault.Mode == "slow") await Task.Delay(fault.DelayMs);
    var key = request.Headers["Idempotency-Key"].ToString();
    var (result, replay) = store.Add(task, key);
    Console.WriteLine($"{StudentInfo.Tag} POST task={result.TaskNo} key={key} replay={replay}");
    if (fault.Mode == "lose-reply") return Results.StatusCode(500);
    return Results.Json(result, statusCode: replay ? 200 : 201);
});
app.MapGet("/api/tasks", (WorkStore store) => new { student = StudentInfo.Mssv, count = store.Count, tasks = store.All() });
app.MapPost("/admin/fault", (FaultRequest request, FaultSwitch faults) =>
{
    faults.Set(request.Mode, request.Count, request.DelayMs);
    return Results.Ok(request);
});
app.MapDelete("/admin/fault", (FaultSwitch faults) => { faults.Set("none", 0, 0); return Results.NoContent(); });
app.Run();
return 0;

public record BackendTask(int JobId, string Title);
public record TaskResult(int TaskNo, int JobId, string Title, string Backend, bool Replay);
public record FaultRequest(string Mode, int Count = 1, int DelayMs = 3000);
public sealed class FaultSwitch
{
    private readonly object gate = new();
    private string mode = "none";
    private int remaining, delay;
    public void Set(string m, int n, int d) { lock (gate) { mode = m; remaining = n; delay = d; } }
    public (string Mode, int DelayMs) Take()
    {
        lock (gate) { return remaining-- > 0 ? (mode, delay) : ("none", 0); }
    }
}
public sealed class WorkStore
{
    private readonly object gate = new();
    private readonly List<(TaskResult Result, bool Done)> tasks = [];
    private readonly Dictionary<string, TaskResult> keys = [];
    public int Count { get { lock (gate) return tasks.Count; } }
    public int Processed { get { lock (gate) return tasks.Count(t => t.Done); } }
    public (TaskResult, bool) Add(BackendTask task, string key)
    {
        lock (gate)
        {
            if (key.Length > 0 && keys.TryGetValue(key, out var old)) return (old with { Replay = true }, true);
            var result = new TaskResult(tasks.Count + 1, task.JobId, task.Title, Environment.MachineName, false);
            tasks.Add((result, false));
            if (key.Length > 0) keys[key] = result;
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
    public object[] All() { lock (gate) return tasks.Select(t => (object)new { t.Result.TaskNo, t.Result.JobId, t.Result.Title, t.Done }).ToArray(); }
}
public sealed class DemoWorker(WorkStore store, ILogger<DemoWorker> log, IConfiguration config) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        log.LogInformation("{Tag} Worker bat dau PID={Pid} May={Machine}", StudentInfo.Tag, Environment.ProcessId, Environment.MachineName);
        try
        {
            while (!stop.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(config.GetValue("TaskIntervalSeconds", 5)), stop);
                int done = store.ProcessPending();
                if (done > 0) log.LogInformation("{Tag} Xu ly {Done} task", StudentInfo.Tag, done);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
    }
    public override async Task StopAsync(CancellationToken stop)
    {
        int last = store.ProcessPending();
        log.LogInformation("{Tag} Worker dung em, xu ly not {Last} task", StudentInfo.Tag, last);
        await base.StopAsync(stop);
    }
}
