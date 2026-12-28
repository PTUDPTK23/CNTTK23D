using System;
using System.Linq;
using System.Net.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddEnvironmentVariables("DEMO_");
builder.Configuration.AddCommandLine(args);

builder.Services.AddHttpClient();

var backendUrl = builder.Configuration["BackendUrl"] ?? "http://localhost:5100";

builder.Services.AddHealthChecks()
    .AddCheck("backend", () =>
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            var targetUrl = backendUrl.TrimEnd('/') + "/health";
            var response = client.GetAsync(targetUrl).GetAwaiter().GetResult();

            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy($"Backend reachable ({targetUrl})")
                : HealthCheckResult.Unhealthy($"Backend returned {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy($"Backend unreachable: {ex.Message}");
        }
    }, tags: new[] { "ready" });

var app = builder.Build();

if (args.Contains("--health"))
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try
    {
        var r = await probe.GetAsync("http://localhost:8080/health");
        return r.IsSuccessStatusCode ? 0 : 1;
    }
    catch
    {
        return 1;
    }
}

app.MapGet("/", () => Results.Ok(new
{
    student = "dtc245200659",
    job = "opsdemo",
    runMode = builder.Configuration["DEMO_RunMode"] ?? "default",
    backendUrl
}));

app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

await app.RunAsync();
return 0;
