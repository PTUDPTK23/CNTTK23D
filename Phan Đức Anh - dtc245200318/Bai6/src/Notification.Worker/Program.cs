using Notification.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<SharedQueueNotificationWorker>();
await builder.Build().RunAsync();
