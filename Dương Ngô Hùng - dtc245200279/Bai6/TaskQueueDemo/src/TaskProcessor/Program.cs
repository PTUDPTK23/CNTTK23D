using RabbitMQ.Client;
using TaskProcessor;

var builder = Host.CreateApplicationBuilder(args);

// Ma nguon 6.8, 6.9: mot connection singleton dung suot ung dung, tu ket noi lai khi broker mat.
builder.Services.AddSingleton<IConnection>(_ =>
{
    var factory = new ConnectionFactory
    {
        HostName = builder.Configuration["RabbitMQ:HostName"] ?? "localhost",
        AutomaticRecoveryEnabled = true,
        NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
    };
    var name = builder.Configuration["Worker:Name"] ?? "W1";
    return factory.CreateConnectionAsync($"TaskProcessor-{name}").GetAwaiter().GetResult();
});

builder.Services.AddHostedService<QueueWorker>();
builder.Build().Run();
