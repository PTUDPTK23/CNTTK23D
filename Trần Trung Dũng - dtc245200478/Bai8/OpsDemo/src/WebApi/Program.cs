using System.Diagnostics;
using System.Text.Json;

if (args.Contains("--health")) { Environment.ExitCode = await HealthProbe.RunAsync(); return; }

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables("DEMO_").AddCommandLine(args);
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
builder.Services.AddHttpClient("Backend", c => c.BaseAddress = new Uri(backendUrl));
builder.Services.AddHealthChecks();
var app = builder.Build();
app.MapHealthChecks("/health");
var student = StudentInfo.Mssv;
app.MapGet("/api/config", () => new
{
    student, runMode = app.Configuration["RunMode"], backendUrl, machine = Environment.MachineName
});
app.MapGet("/api/status", async (IHttpClientFactory factory, CancellationToken ct) =>
{
    var sw = Stopwatch.StartNew();
    var backend = await factory.CreateClient("Backend").GetFromJsonAsync<JsonElement>("/api/work", ct);
    return new { student, webapi = Environment.MachineName, processId = Environment.ProcessId,
        elapsedMs = sw.ElapsedMilliseconds, backend };
});
app.Logger.LogInformation("{Tag} WebApi PID={PID} -> {Backend}", StudentInfo.Tag, Environment.ProcessId, backendUrl);
app.Run();
