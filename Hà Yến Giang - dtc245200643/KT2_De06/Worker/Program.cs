using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync("conference.tickets", durable: true,
    exclusive: false, autoDelete: false);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += (_, ea) =>
{
    var t = JsonSerializer.Deserialize<TicketOrder>(ea.Body.Span)!;
    Console.WriteLine($"{t.TicketCode} | {t.OrganizationName} | {t.Quantity}");
    return Task.CompletedTask;
};
await channel.BasicConsumeAsync("conference.tickets", autoAck: true, consumer: consumer);
Console.WriteLine("Worker dang cho... Nhan Enter de thoat");
Console.ReadLine();
record TicketOrder(string TicketCode, string OrganizationName, int Quantity);