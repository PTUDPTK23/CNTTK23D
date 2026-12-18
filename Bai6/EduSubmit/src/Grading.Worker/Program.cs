using Grading.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<GradingWorker>();
await builder.Build().RunAsync();
