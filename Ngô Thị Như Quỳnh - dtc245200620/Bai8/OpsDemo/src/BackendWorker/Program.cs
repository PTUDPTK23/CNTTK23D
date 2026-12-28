if (args.Contains("--health")) return await HealthProbe.RunAsync();
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<BackendState>();
builder.Services.AddHostedService<TaskProcessor>();
builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = TimeSpan.FromSeconds(8));
var app = builder.Build();
app.MapHealthChecks("/health");
app.MapGet("/", () => new { student = StudentInfo.Mssv, machine = Environment.MachineName });

var calls = 0;
app.MapGet("/api/work", async (BackendState state, CancellationToken ct) =>
{
    var current = Interlocked.Increment(ref calls);
    var fault = state.TakeFault();
    if (fault.Mode == "fail") return Results.StatusCode(503);
    if (fault.Mode == "slow") await Task.Delay(fault.DelayMs, ct);
    return Results.Ok(new
    {
        student = StudentInfo.Mssv, backend = Environment.MachineName,
        processId = Environment.ProcessId, calls = current,
        tasksReceived = state.Tasks().Length, tasksProcessed = state.Tasks().Count(x => x.Done)
    });
});
app.MapPost("/api/tasks", async (BackendTask task, HttpRequest request, BackendState state, CancellationToken ct) =>
{
    var fault = state.TakeFault();
    if (fault.Mode == "fail") return Results.StatusCode(503);
    if (fault.Mode == "slow") await Task.Delay(fault.DelayMs, ct);
    var result = state.Add(task, request.Headers["Idempotency-Key"].ToString());
    app.Logger.LogInformation("{Tag} Job {JobId} -> task {TaskNo}, replay={Replay}",
        StudentInfo.Tag, result.JobId, result.TaskNo, result.Replay);
    if (fault.Mode == "lose-reply") return Results.StatusCode(500);
    return Results.Json(result, statusCode: result.Replay ? 200 : 201);
});
app.MapGet("/api/tasks", (BackendState state) =>
{
    var tasks = state.Tasks();
    return Results.Ok(new { student = StudentInfo.Mssv, count = tasks.Length, tasks });
});
app.MapPost("/admin/fault", (Fault fault, BackendState state) =>
{
    if (fault.Mode is not ("fail" or "slow" or "lose-reply") || fault.Count < 1 ||
        fault.DelayMs is < 0 or > 30000) return Results.BadRequest();
    state.SetFault(fault);
    return Results.Ok(new { student = StudentInfo.Mssv, fault });
});
app.MapDelete("/admin/fault", (BackendState state) =>
{
    state.SetFault(new Fault("none", 0));
    return Results.NoContent();
});
app.Run(builder.Configuration["urls"] ?? "http://localhost:5100");
return 0;

sealed record StoredTask(int TaskNo, int JobId, string Title, bool Done = false);
sealed class BackendState
{
    private readonly Lock gate = new();
    private readonly List<StoredTask> tasks = [];
    private readonly Dictionary<string, BackendResult> keys = new(StringComparer.Ordinal);
    private Fault fault = new("none", 0);

    public void SetFault(Fault value) { lock (gate) fault = value; }
    public Fault TakeFault()
    {
        lock (gate)
        {
            if (fault.Count <= 0) return new Fault("none", 0);
            var selected = fault;
            fault = fault with { Count = fault.Count - 1 };
            return selected;
        }
    }
    public BackendResult Add(BackendTask task, string key)
    {
        lock (gate)
        {
            if (key.Length > 0 && keys.TryGetValue(key, out var previous))
                return previous with { Replay = true };
            var result = new BackendResult(tasks.Count + 1, task.JobId, task.Title);
            tasks.Add(new StoredTask(result.TaskNo, result.JobId, result.Title));
            if (key.Length > 0) keys.Add(key, result);
            return result;
        }
    }
    public StoredTask[] Tasks() { lock (gate) return tasks.ToArray(); }
    public int ProcessPending()
    {
        lock (gate)
        {
            var processed = 0;
            for (var index = 0; index < tasks.Count; index++)
            {
                if (tasks[index].Done) continue;
                tasks[index] = tasks[index] with { Done = true };
                processed++;
            }
            return processed;
        }
    }
}
sealed class TaskProcessor(BackendState state, IConfiguration config, ILogger<TaskProcessor> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        log.LogInformation("{Tag} Worker bat dau. PID={Pid} May={Machine}", StudentInfo.Tag,
            Environment.ProcessId, Environment.MachineName);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(config.GetValue("TaskIntervalSeconds", 5)));
        while (await timer.WaitForNextTickAsync(ct))
        {
            var done = state.ProcessPending();
            if (done > 0) log.LogInformation("{Tag} Xu ly {Done} task", StudentInfo.Tag, done);
        }
    }
    public override async Task StopAsync(CancellationToken ct)
    {
        await base.StopAsync(ct);
        log.LogInformation("{Tag} Worker dang dung (SIGTERM). Xu ly not {Done} task. Tam biet!",
            StudentInfo.Tag, state.ProcessPending());
    }
}
