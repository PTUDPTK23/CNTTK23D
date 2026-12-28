using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Worker;
using RabbitMQ.Client;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSingleton(new ConnectionFactory
{
    HostName = builder.Configuration["RabbitMQ:HostName"] ?? "localhost",
    AutomaticRecoveryEnabled = true
});
builder.Services.AddHostedService<MealWorker>();
await builder.Build().RunAsync();
