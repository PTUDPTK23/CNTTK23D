using RabbitMQ.Client;
using TaskProcessor;

var builder = Host.CreateApplicationBuilder(args);
var factory = new ConnectionFactory
{
    HostName = builder.Configuration["RabbitMQ:HostName"] ?? "localhost",
    AutomaticRecoveryEnabled = true,
    NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
};
var name = builder.Configuration["Worker:Name"] ?? "W1";
await using var connection = await factory.CreateConnectionAsync($"TaskProcessor.{name}");
builder.Services.AddSingleton<IConnection>(connection);
builder.Services.AddHostedService<QueueWorker>();
await builder.Build().RunAsync();
