if (args.Contains("--health")) { Environment.ExitCode = await HealthProbe.RunAsync(); return; }

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");
int calls = 0;
app.MapGet("/api/work", () => new
{
    student = StudentInfo.Mssv, backend = Environment.MachineName,
    processId = Environment.ProcessId, calls = Interlocked.Increment(ref calls)
});
app.Logger.LogInformation("{Tag} BackendWorker PID={PID}", StudentInfo.Tag, Environment.ProcessId);
app.Run();
