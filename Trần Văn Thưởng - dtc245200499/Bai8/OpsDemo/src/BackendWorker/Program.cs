
using System.Collections.Concurrent;
using OpsDemo.Shared;
if (args.Contains("--health")) { try { using var hc = new HttpClient(); using var r = await hc.GetAsync("http://localhost:8080/health"); return r.IsSuccessStatusCode ? 0 : 1; } catch { return 1; } }
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["Urls"] ?? "http://localhost:5100");
builder.Logging.AddJsonConsole();
var tasks = new ConcurrentDictionary<long, WorkResult>();
var keys = new ConcurrentDictionary<string, WorkResult>(StringComparer.Ordinal);
var nextTask = 0L;
var faults = new FaultState();
var app = builder.Build();
app.MapGet("/", () => new { service = "BackendWorker", student = StudentInfo.Mssv, machine = Environment.MachineName });
app.MapGet("/health", () => Results.Text("Healthy"));
app.MapGet("/health/ready", () => Results.Ok(new { status = "Healthy", service = "BackendWorker" }));
app.MapGet("/api/tasks", () => Results.Ok(new { student = StudentInfo.Mssv, machine = Environment.MachineName, tasks = tasks.Values.OrderBy(x => x.TaskId) }));
app.MapPost("/admin/fault", (FaultRequest request) => { faults.Set(request.Mode, request.Count, request.DelayMs); return Results.Ok(new { request.Mode, request.Count, request.DelayMs }); });
app.MapDelete("/admin/fault", () => { faults.Set("", 0, 0); return Results.NoContent(); });
app.MapGet("/api/work", async (HttpContext ctx) => {
    var fault = faults.Take();
    if (fault.Mode == "fail") return Results.StatusCode(503);
    if (fault.Mode == "slow") await Task.Delay(fault.DelayMs, ctx.RequestAborted);
    return Results.Ok(new { status = "Healthy", student = StudentInfo.Mssv, machine = Environment.MachineName });
});
app.MapPost("/api/jobs", async (WorkRequest request, HttpContext ctx) => {
    var key = ctx.Request.Headers["Idempotency-Key"].ToString();
    if (key.Length > 0 && keys.TryGetValue(key, out var old)) return Results.Ok(old with { Replay = true });
    var fault = faults.Take();
    if (fault.Mode == "fail") return Results.StatusCode(503);
    if (fault.Mode == "slow") await Task.Delay(fault.DelayMs, ctx.RequestAborted);
    var result = new WorkResult(Interlocked.Increment(ref nextTask), request.JobId, false, DateTimeOffset.UtcNow, Environment.MachineName);
    tasks[result.TaskId] = result;
    if (key.Length > 0) keys.TryAdd(key, result);
    if (fault.Mode == "lose-reply") return Results.StatusCode(500);
    return Results.Ok(result);
});
app.Run();
return 0;

sealed record FaultRequest(string Mode, int Count, int DelayMs = 3000);
sealed class FaultState { private readonly object gate = new(); private string mode = ""; private int count; private int delay; public void Set(string m,int c,int d){lock(gate){mode=m;count=c;delay=d;}} public (string Mode,int DelayMs) Take(){lock(gate){if(count<=0)return ("",0);count--;var value=(mode,delay);if(count==0&&mode!="lose-reply")mode="";if(count==0&&value.mode=="lose-reply")mode="";return value;}} }
