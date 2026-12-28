
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OpsDemo.Shared;
if (args.Contains("--health")) { try { using var hc = new HttpClient(); using var r = await hc.GetAsync("http://localhost:8080/health"); return r.IsSuccessStatusCode ? 0 : 1; } catch { return 1; } }
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["Urls"] ?? "http://localhost:5000");
builder.Logging.AddJsonConsole();
var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";
builder.Services.AddHttpClient("backend", c => c.BaseAddress = new Uri(backendUrl));
var app = builder.Build();
app.MapGet("/", () => new { service = "WebApi", student = StudentInfo.Mssv, machine = Environment.MachineName });
app.MapGet("/health", () => Results.Text("Healthy"));
app.MapGet("/health/ready", async (IHttpClientFactory factory) => { try { var r=await factory.CreateClient("backend").GetAsync("/health"); return r.IsSuccessStatusCode ? Results.Text("Healthy") : Results.StatusCode(503); } catch { return Results.StatusCode(503); } });
app.MapGet("/api/config", (IConfiguration config) => Results.Ok(new { runMode=config["DEMO_RunMode"] ?? "appsettings.json", backendUrl, student=StudentInfo.Mssv }));
app.MapGet("/api/status", async (IHttpClientFactory factory, ILoggerFactory loggerFactory, CancellationToken ct) => {
    var logger=loggerFactory.CreateLogger("WebApi.Retry");
    var client=factory.CreateClient("backend");
    var delays=new[]{500,1000,2000};
    for(var attempt=0;attempt<=3;attempt++) {
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct); timeout.CancelAfter(TimeSpan.FromSeconds(2));
        try { using var response=await client.GetAsync("/api/work",timeout.Token); if(response.IsSuccessStatusCode) return Results.Content(await response.Content.ReadAsStringAsync(ct),"application/json"); if((int)response.StatusCode<500) return Results.StatusCode((int)response.StatusCode); if(attempt==3)return Results.Problem("Backend khong tra loi",statusCode:503); }
        catch(OperationCanceledException) when(!ct.IsCancellationRequested) { if(attempt==3)return Results.Problem("Backend timeout",statusCode:503); }
        catch(HttpRequestException) { if(attempt==3)return Results.Problem("Backend khong tra loi",statusCode:503); }
        var wait=delays[attempt]+Random.Shared.Next(-100,101); logger.LogWarning("Thu lai lan {Attempt} sau {DelayMs} ms [{Student}]",attempt+1,wait,StudentInfo.Mssv); await Task.Delay(wait,ct);
    }
    return Results.StatusCode(503);
});
app.MapPost("/api/jobs", async (JobRequest request, HttpContext context, IHttpClientFactory factory, ILoggerFactory logs) => {
    if(string.IsNullOrWhiteSpace(request.Title)) return Results.BadRequest(new { error="title is required" });
    var client=factory.CreateClient("backend");
    for(var attempt=0;attempt<=3;attempt++) {
        using var msg=new HttpRequestMessage(HttpMethod.Post,"/api/jobs") { Content=JsonContent.Create(request) };
        if(context.Request.Headers.TryGetValue("Idempotency-Key",out var key)) msg.Headers.TryAddWithoutValidation("Idempotency-Key",key.ToString());
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);timeout.CancelAfter(TimeSpan.FromSeconds(2));
        try { using var response=await client.SendAsync(msg,timeout.Token); var body=await response.Content.ReadAsStringAsync(timeout.Token); if(response.IsSuccessStatusCode) return Results.Content(body,"application/json"); if((int)response.StatusCode<500||attempt==3)return Results.Problem("Backend khong tra loi",statusCode:503); }
        catch(Exception ex) when(ex is HttpRequestException||ex is OperationCanceledException) { if(attempt==3)return Results.Problem("Backend khong tra loi",statusCode:503); }
        var delay=(new[]{500,1000,2000})[attempt]+Random.Shared.Next(-100,101); logs.CreateLogger("WebApi.Retry").LogWarning("Thu lai lan {Attempt} sau {DelayMs} ms [{Student}]",attempt+1,delay,StudentInfo.Mssv); await Task.Delay(delay,context.RequestAborted);
    }
    return Results.StatusCode(503);
});
app.Run();
return 0;
record JobRequest(long JobId,string Title);



