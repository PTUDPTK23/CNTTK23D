using System.Text.Json;
using Conference;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var builder = Host.CreateApplicationBuilder();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
using var host = builder.Build();
var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(TicketMessage.QueueName, durable: true, exclusive: false, autoDelete: false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += (_, delivery) =>
{
    var ticket = JsonSerializer.Deserialize<TicketMessage>(delivery.Body.Span);
    if (ticket is not null)
        Console.WriteLine($"{ticket.ReceiptCode} | {ticket.UnitName} | {ticket.TicketCount}");
    return Task.CompletedTask;
};

await channel.BasicConsumeAsync(TicketMessage.QueueName, autoAck: true, consumer);
Console.WriteLine($"đang chờ phiếu từ {TicketMessage.QueueName}...");
await host.StartAsync();
await host.WaitForShutdownAsync();
