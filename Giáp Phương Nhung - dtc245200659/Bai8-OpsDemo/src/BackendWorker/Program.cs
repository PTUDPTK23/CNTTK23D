using System.Collections.Concurrent;
using OpsDemo.Shared;

var builder = WebApplication.CreateBuilder(args);
var stats = new BackendStats();
builder.Services.AddSingleton(stats);
builder.Services.AddHostedService<TaskWorker>();

var app = builder.Build();

app.MapGet("/api/backend-status", () =>
{
    var count = Interlocked.Increment(ref stats.Calls);
    return Results.Ok(new
    {
        backend = "vm",
        student = StudentInfo.Mssv,
        job = StudentInfo.JobCode,
        processId = Environment.ProcessId,
        calls = count,
        tasksReceived = stats.TasksReceived
    });
});

Console.WriteLine($"[{StudentInfo.Mssv}] BackendWorker listening on http://localhost:5100 (pid={Environment.ProcessId})");
app.Run("http://localhost:5100");

sealed class BackendStats
{
    public int Calls;
    public int TasksReceived;
}

sealed class TaskWorker(BackendStats stats) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var n = Interlocked.Increment(ref stats.TasksReceived);
            Console.WriteLine($"[{StudentInfo.Mssv}] Xu ly #{n} task (job={StudentInfo.JobCode})");
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }
}
