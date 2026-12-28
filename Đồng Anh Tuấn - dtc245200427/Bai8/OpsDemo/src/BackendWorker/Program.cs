using Microsoft.AspNetCore.Diagnostics.HealthChecks;

if (args.Contains("--health"))
{
    try
    {
        using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        var response = await probe.GetAsync("http://localhost:8080/health");
        return response.IsSuccessStatusCode ? 0 : 1;
    }
    catch (HttpRequestException) { return 1; }
    catch (TaskCanceledException) { return 1; }
}

var builder = WebApplication.CreateBuilder(args);
 builder.Logging.ClearProviders();
 builder.Logging.AddConsole();
builder.Services.AddSingleton<DemoStore>();
builder.Services.AddHostedService<DemoWorker>();
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");
app.MapGet("/api/work", (DemoStore store) => store.Work());
app.MapPost("/admin/fault", (FaultRequest fault, DemoStore store) =>
{
    if (fault.Count < 0 || fault.DelayMs < 0 || fault.Mode is not ("none" or "fail" or "slow" or "lose-reply"))
        return Results.BadRequest(new { error = "Mode hoac tham so khong hop le" });
    store.SetFault(fault);
    return Results.Ok(new { student = StudentInfo.Mssv, fault.Mode, fault.Count, fault.DelayMs });
});
app.MapPost("/api/tasks", (JobRequest job, HttpContext context, DemoStore store) =>
{
    var key = context.Request.Headers["Idempotency-Key"].ToString();
    var result = store.AddTask(job.JobId, key);
    if (result.LostReply)
        return Results.Json(new { error = "Gia lap mat phan hoi" }, statusCode: 500);
    return Results.Created($"/api/tasks/{result.TaskNo}", new { student = StudentInfo.Mssv, result.TaskNo, job.JobId });
});
app.MapGet("/api/tasks", (DemoStore store) => { var tasks = store.Snapshot(); return Results.Ok(new { student = StudentInfo.Mssv, count = tasks.Count, tasks }); });
app.Run();
return 0;

public record FaultRequest(string Mode, int Count = 1, int DelayMs = 3000);
public record JobRequest(int JobId);
public record DemoTask(int TaskNo, int JobId);

public class DemoStore(ILogger<DemoStore> logger)
{
    private readonly object gate = new();
    private readonly List<DemoTask> tasks = [];
    private readonly Dictionary<string, DemoTask> keys = new();
    private string mode = "none";
    private int remaining, delayMs = 3000, calls, processed;
    public void SetFault(FaultRequest fault)
    {
        lock (gate) { mode = fault.Mode; remaining = fault.Count; delayMs = fault.DelayMs; }
    }
    public IResult Work()
    {
        string current;
        int delay, call;
        lock (gate)
        {
            call = ++calls;
            current = remaining > 0 ? mode : "none";
            if (remaining > 0) remaining--;
            delay = delayMs;
        }
        logger.LogInformation("{Tag} Nhan GET /api/work lan {Call} (loi gia lap: {Mode})", StudentInfo.Tag, call, current);
        if (current == "fail") return Results.StatusCode(503);
        if (current == "slow") Thread.Sleep(delay);
        return Results.Ok(new { student = StudentInfo.Mssv, backend = Environment.MachineName, processId = Environment.ProcessId, calls = call, tasksReceived = Snapshot().Count });
    }
    public (int TaskNo, bool LostReply) AddTask(int jobId, string key)
    {
        lock (gate)
        {
            if (key.Length > 0 && keys.TryGetValue(key, out var existing))
            {
                logger.LogInformation("{Tag} job={JobId} key={Key} -> task #{TaskNo} (TRUNG KHOA - tra lai ket qua cu)",
                    StudentInfo.Tag, jobId, key, existing.TaskNo);
                return (existing.TaskNo, false);
            }
            var task = new DemoTask(tasks.Count + 1, jobId);
            tasks.Add(task);
            if (key.Length > 0) keys[key] = task;
            logger.LogInformation("{Tag} Nhan POST /api/tasks job={JobId} key={Key} -> task #{TaskNo}",
                StudentInfo.Tag, jobId, key.Length == 0 ? "(khong co)" : key, task.TaskNo);
            bool lose = mode == "lose-reply" && remaining > 0;
            if (lose)
            {
                remaining--;
                logger.LogWarning("{Tag} Da xu ly task #{TaskNo} nhung GIA LAP MAT PHAN HOI", StudentInfo.Tag, task.TaskNo);
            }
            return (task.TaskNo, lose);
        }
    }
    public List<DemoTask> Snapshot() { lock (gate) return [.. tasks]; }
    public int ProcessPending()
    {
        lock (gate) { int count = tasks.Count - processed; processed = tasks.Count; return count; }
    }
    public int Processed { get { lock (gate) return processed; } }
}

public class DemoWorker(DemoStore store, ILogger<DemoWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("{Tag} Worker bat dau. PID={Pid}, May={Machine}", StudentInfo.Tag, Environment.ProcessId, Environment.MachineName);
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                var count = store.ProcessPending();
                if (count > 0) logger.LogInformation("{Tag} Xu ly {Count} task", StudentInfo.Tag, count);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
    public override async Task StopAsync(CancellationToken ct)
    {
        var last = store.ProcessPending();
        logger.LogInformation("{Tag} Worker dang dung (SIGTERM)... xu ly not {Last} task, da xu ly {TaskCount} task. Tam biet!",
            StudentInfo.Tag, last, store.Processed);
        await base.StopAsync(ct);
    }
}
