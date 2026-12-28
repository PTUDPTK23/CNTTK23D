using System.Text;
using System.Text.Json;
using Kttx2;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

Console.OutputEncoding = Encoding.UTF8;
await using var connection = await Kitchen.CreateFactory().CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await Kitchen.DeclareQueueAsync(channel);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, message) =>
{
    MealTicket? ticket;
    try
    {
        ticket = JsonSerializer.Deserialize<MealTicket>(message.Body.Span);
        if (ticket is null || string.IsNullOrWhiteSpace(ticket.TicketId)
            || string.IsNullOrWhiteSpace(ticket.GroupName) || ticket.MealCount < 1)
            throw new JsonException("Thiếu hoặc sai thông tin phiếu.");
    }
    catch (JsonException)
    {
        Console.Error.WriteLine("Từ chối phiếu JSON không hợp lệ.");
        await channel.BasicRejectAsync(message.DeliveryTag, requeue: false);
        return;
    }

    var name = ticket.GroupName.ReplaceLineEndings(" ");
    Console.WriteLine($"Mã phiếu: {ticket.TicketId} | Tên đoàn: {name} | Số suất ăn: {ticket.MealCount}");
    await channel.BasicAckAsync(message.DeliveryTag, multiple: false);
};

using var stopping = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stopping.Cancel(); };
await channel.BasicConsumeAsync(Kitchen.QueueName, autoAck: false, consumer: consumer);
Console.WriteLine($"Bếp đang chờ phiếu trên {Kitchen.QueueName}. Nhấn Ctrl+C để dừng.");
try
{
    await Task.Delay(Timeout.Infinite, stopping.Token);
}
catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
