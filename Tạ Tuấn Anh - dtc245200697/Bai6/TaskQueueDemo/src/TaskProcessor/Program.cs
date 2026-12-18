using RabbitMQ.Client;
using TaskProcessor;

var builder = Host.CreateApplicationBuilder(args);
var rabbitMqHostName = builder.Configuration["RabbitMQ:HostName"] ?? "localhost";
builder.Services.AddSingleton<IConnection>(_ =>
{
    var factory = new ConnectionFactory
    {
        HostName = rabbitMqHostName,
        AutomaticRecoveryEnabled = true,
        NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
    };

    return factory.CreateConnectionAsync("TaskProcessor").GetAwaiter().GetResult();
});
builder.Services.AddHostedService<QueueWorker>();

var host = builder.Build();
await host.RunAsync();
