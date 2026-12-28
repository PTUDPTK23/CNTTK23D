using Grading.Worker;
using EduSubmit.Contracts;

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch { return 1; }
}
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddHostedService<GradingConsumer>();
var app = builder.Build();
app.MapHealthChecks("/health");
app.MapGet("/", () => new { service = "Grading.Worker (Bai 8)", student = StudentInfo.Mssv, machine = Environment.MachineName });
app.Run();
return 0;
