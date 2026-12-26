using RabbitMQ.Client;
using TaskProcessor;

var builder = Host.CreateApplicationBuilder(args);
var factory = new ConnectionFactory
{
    HostName = builder.Configuration["RabbitMQ:HostName"] ?? "localhost",
    AutomaticRecoveryEnabled = true,
    NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
};
await using var connection = await factory.CreateConnectionAsync("TaskProcessor");
builder.Services.AddSingleton<IConnection>(connection);
builder.Services.AddHostedService<QueueWorker>();

using var host = builder.Build();
await host.RunAsync();
