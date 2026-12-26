using RabbitMQ.Client;
using Grading.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSingleton<IConnection>(_ =>
{
    var factory = new ConnectionFactory
    {
        HostName = builder.Configuration["RabbitMQ:HostName"] ?? "localhost",
        Port = builder.Configuration.GetValue("RabbitMQ:Port", 5672),
        UserName = builder.Configuration["RabbitMQ:UserName"] ?? "guest",
        Password = builder.Configuration["RabbitMQ:Password"] ?? "guest",
        AutomaticRecoveryEnabled = true,
        NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
    };
    return factory.CreateConnectionAsync("Grading.Worker").GetAwaiter().GetResult();
});
builder.Services.AddHostedService<GradingQueueWorker>();
builder.Build().Run();
