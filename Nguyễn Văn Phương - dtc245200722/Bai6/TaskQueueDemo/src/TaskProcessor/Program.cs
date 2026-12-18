using RabbitMQ.Client;
using TaskProcessor;

// Worker Service = Web API bo phan HTTP: Host quan ly vong doi, khong mo cong
var builder = Host.CreateApplicationBuilder(args);

// 6.8 + 6.9: MOT connection cho ca ung dung (singleton), tu phuc hoi khi mat ket noi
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
