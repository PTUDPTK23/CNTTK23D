
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

Console.WriteLine("Dang khoi dong TicketWorker...");

var factory = new ConnectionFactory
{
    HostName = "localhost"
};

await using var connection =
    await factory.CreateConnectionAsync();

await using var channel =
    await connection.CreateChannelAsync();

// Cau 7: Worker tu khai bao queue
await channel.QueueDeclareAsync(
    queue: "conference.tickets",
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

Console.WriteLine("Da ket noi RabbitMQ.");
Console.WriteLine("Dang cho phieu tu conference.tickets...");

// Dang ky consumer
var consumer = new AsyncEventingBasicConsumer(channel);

consumer.ReceivedAsync += async (sender, ea) =>
{
    // Cau 8: Doc va giai ma JSON
    string json = Encoding.UTF8.GetString(ea.Body.ToArray());

    using var doc = JsonDocument.Parse(json);
    var ticket = doc.RootElement;

    string ticketId =
        ticket.GetProperty("TicketId").GetString() ?? "";

    string unitName =
        ticket.GetProperty("UnitName").GetString() ?? "";

    int ticketCount =
        ticket.GetProperty("TicketCount").GetInt32();

    Console.WriteLine(
        $"Ma phieu: {ticketId} | " +
        $"Don vi: {unitName} | " +
        $"So ve: {ticketCount}");

    await Task.CompletedTask;
};

await channel.BasicConsumeAsync(
    queue: "conference.tickets",
    autoAck: true,
    consumer: consumer);

// Giu Worker chay lien tuc
await Task.Delay(Timeout.Infinite);
