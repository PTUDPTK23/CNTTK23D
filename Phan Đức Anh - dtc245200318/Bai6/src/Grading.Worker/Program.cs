using Grading.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHttpClient("SubmissionApi", client =>
{
    var apiBaseUrl = builder.Configuration["SubmissionApi:BaseUrl"]
        ?? Environment.GetEnvironmentVariable("SUBMISSION_API_URL")
        ?? "http://localhost:5000";
    client.BaseAddress = new Uri(apiBaseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddHostedService<GradingWorkerService>();

await builder.Build().RunAsync();
