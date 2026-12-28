if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.Logger.LogInformation("{Tag} BackendWorker started PID={Pid}", StudentInfo.Tag, Environment.ProcessId);
app.MapGet("/health", () => Results.Ok(new { status = "healthy", pid = Environment.ProcessId }));
app.MapGet("/health/ready", () => Results.Ok(new { status = "ready", pid = Environment.ProcessId }));
app.MapGet("/", () => $"BackendWorker {StudentInfo.Tag}");
app.MapGet("/api/work", (ILogger<Program> log) => { log.LogInformation("{Tag} work request PID={Pid}", StudentInfo.Tag, Environment.ProcessId); return Results.Ok(new { student = StudentInfo.Mssv, processId = Environment.ProcessId }); });
app.Run();
