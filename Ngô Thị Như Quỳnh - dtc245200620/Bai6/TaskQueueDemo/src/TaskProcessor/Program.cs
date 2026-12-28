using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using TaskProcessor;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var builder = Host.CreateApplicationBuilder(args);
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

try
{
    await builder.Build().RunAsync();
}
catch (BrokerUnreachableException)
{
    Console.Error.WriteLine("Chưa kết nối được RabbitMQ. Kiểm tra broker rồi chạy lại worker.");
    Environment.ExitCode = 1;
}