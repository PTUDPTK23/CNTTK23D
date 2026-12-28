using System.Diagnostics;
var builder = WebApplication.CreateBuilder(args);
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
builder.Services.AddHttpClient("Backend", c => {
    c.BaseAddress = new Uri(backendUrl);
    c.Timeout = TimeSpan.FromSeconds(5);
});
var app = builder.Build();
app.MapGet("/", () => $"WebApi {StudentInfo.Tag} dang chay tren may {Environment.MachineName}.");
app.MapGet("/api/status", async (IHttpClientFactory factory, CancellationToken ct) => {
    var sw = Stopwatch.StartNew();
    try {
        var backend = await factory.CreateClient("Backend").GetFromJsonAsync<BackendWork>("/api/work", ct);
        return Results.Ok(new { student = StudentInfo.Mssv, webapi = Environment.MachineName, elapsedMs = sw.ElapsedMilliseconds, backend });
    } catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) {
        return Results.Problem(title: "Backend khong tra loi", detail: $"Sau {sw.ElapsedMilliseconds} ms. Loi: {ex.GetType().Name}", statusCode: 503);
    }
});
app.Run();
public sealed record BackendWork(string Student, string Backend, int ProcessId, long Calls, int TasksReceived, int TasksProcessed);
