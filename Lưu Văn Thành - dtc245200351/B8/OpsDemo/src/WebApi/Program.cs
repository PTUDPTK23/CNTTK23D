using System.Net;
if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}
var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables("DEMO_");
builder.Configuration.AddCommandLine(args);
builder.Services.AddHttpClient();
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
var runMode = builder.Configuration["RunMode"] ?? "dotnet-run";
var app = builder.Build();
app.Logger.LogInformation("{Tag} WebApi started PID={Pid}", StudentInfo.Tag, Environment.ProcessId);
app.MapGet("/health", () => Results.Ok(new { status = "healthy", pid = Environment.ProcessId }));
app.MapGet("/health/ready", async (IHttpClientFactory factory) => Results.Ok(new { status = "ready", pid = Environment.ProcessId }));
app.MapGet("/", () => $"WebApi ({runMode}) {StudentInfo.Tag}");
app.MapGet("/api/config", () => Results.Ok(new { student = StudentInfo.Mssv, runMode, backendUrl, machine = Environment.MachineName }));
app.MapGet("/api/status", async (IHttpClientFactory factory) => await factory.CreateClient().GetFromJsonAsync<object>(backendUrl + "/api/work"));
app.Run();


