using System.Net;
using System.Net.Http.Json;
using Shared;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient("backend", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Backend:Url"] ?? "http://localhost:5100");
    client.Timeout = Timeout.InfiniteTimeSpan;
});
var app = builder.Build();
app.MapGet("/health", () => new { student = StudentInfo.Mssv, status = "alive" });
app.MapGet("/api/status", async (IHttpClientFactory factory, IConfiguration config, ILogger<Program> log, CancellationToken ct) =>
{
    var watch = System.Diagnostics.Stopwatch.StartNew();
    try
    {
        var response = await Call(factory, () => new HttpRequestMessage(HttpMethod.Get, "/api/status"), config, log, ct, true);
        using (response) return Results.Json(new { student = StudentInfo.Mssv, runMode = config["RunMode"] ?? "local", elapsedMs = watch.ElapsedMilliseconds, backend = await response.Content.ReadFromJsonAsync<object>(ct) }, statusCode: (int)response.StatusCode);
    }
    catch (HttpRequestException) { return Results.StatusCode(503); }
    catch (TimeoutException) { return Results.StatusCode(504); }
});
app.MapPost("/api/jobs", async (JobRequest body, HttpRequest request, IHttpClientFactory factory, IConfiguration config, ILogger<Program> log, CancellationToken ct) =>
{
    var key = request.Headers["Idempotency-Key"].ToString();
    try
    {
        using var response = await Call(factory, () =>
        {
            var message = new HttpRequestMessage(HttpMethod.Post, "/api/jobs") { Content = JsonContent.Create(body) };
            if (key.Length > 0) message.Headers.Add("Idempotency-Key", key);
            return message;
        }, config, log, ct, key.Length > 0);
        return Results.Text(await response.Content.ReadAsStringAsync(ct), "application/json", statusCode: (int)response.StatusCode);
    }
    catch (HttpRequestException) { return Results.StatusCode(503); }
    catch (TimeoutException) { return Results.StatusCode(504); }
});
app.Run(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") is null ? "http://localhost:5101" : null);
static async Task<HttpResponseMessage> Call(IHttpClientFactory factory, Func<HttpRequestMessage> make, IConfiguration config, ILogger log, CancellationToken ct, bool retry)
{
    using var total = CancellationTokenSource.CreateLinkedTokenSource(ct);
    total.CancelAfter(TimeSpan.FromSeconds(8));
    for (int attempt = 0; ; attempt++)
    {
        using var perCall = CancellationTokenSource.CreateLinkedTokenSource(total.Token);
        perCall.CancelAfter(TimeSpan.FromMilliseconds(config.GetValue("Backend:TimeoutMs", 1000)));
        try
        {
            using var request = make();
            var response = await factory.CreateClient("backend").SendAsync(request, perCall.Token);
            if ((int)response.StatusCode < 500 || !retry || attempt >= 2) return response;
            response.Dispose();
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            if (!retry || attempt >= 2 || total.IsCancellationRequested) throw new TimeoutException();
        }
        catch (HttpRequestException) when (retry && attempt < 2) { }
        log.LogInformation("{Tag} Thu lai lan {Attempt}", StudentInfo.Tag, attempt + 1);
        await Task.Delay(TimeSpan.FromMilliseconds(400 * Math.Pow(2, attempt) + Random.Shared.Next(50, 150)), total.Token);
    }
}
