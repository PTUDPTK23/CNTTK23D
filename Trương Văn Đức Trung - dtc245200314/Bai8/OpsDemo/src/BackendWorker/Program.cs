if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try { return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
    catch (HttpRequestException) { return 1; }
    catch (TaskCanceledException) { return 1; }
}
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
var app = builder.Build();
long calls = 0;
app.MapHealthChecks("/health");
app.MapGet("/", () => $"BackendWorker {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");
app.MapGet("/api/work", () => new {
    student = StudentInfo.Mssv, backend = Environment.MachineName,
    processId = Environment.ProcessId, calls = Interlocked.Increment(ref calls)
});
app.Run();
return 0;
