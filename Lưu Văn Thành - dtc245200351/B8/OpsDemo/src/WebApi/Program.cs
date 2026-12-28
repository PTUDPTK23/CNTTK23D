var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables("DEMO_");
builder.Configuration.AddCommandLine(args);
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
var runMode = builder.Configuration["RunMode"] ?? "dotnet-run";
builder.Services.AddHttpClient("Backend", client => client.BaseAddress = new Uri(backendUrl));
var app = builder.Build();
app.MapGet("/", () => $"WebApi ({runMode}) {StudentInfo.Tag}");
app.MapGet("/api/config", () => Results.Ok(new { student = StudentInfo.Mssv, runMode, backendUrl, machine = Environment.MachineName }));
app.MapGet("/api/status", async (IHttpClientFactory factory) =>
    await factory.CreateClient("Backend").GetFromJsonAsync<object>("/api/work"));
app.Run();