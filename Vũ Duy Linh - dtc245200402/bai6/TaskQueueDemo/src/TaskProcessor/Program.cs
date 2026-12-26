using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;

var builder = Host.CreateApplicationBuilder(args);

// Đăng ký RabbitMQ Connection
builder.Services.AddSingleton<IConnection>(_ =>
{
    var factory = new ConnectionFactory
    {
        HostName = builder.Configuration["RabbitMQ:HostName"]
                   ?? "localhost",

        AutomaticRecoveryEnabled = true,

        NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
    };

    return factory.CreateConnectionAsync()
        .GetAwaiter()
        .GetResult();
});

// Đăng ký QueueWorker
builder.Services.AddHostedService<TaskProcessor.QueueWorker>();

// Khởi chạy Host
await builder.Build().RunAsync();