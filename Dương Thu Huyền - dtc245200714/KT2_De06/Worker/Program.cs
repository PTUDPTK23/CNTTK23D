using System.Text.Json;
using Conference.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
var factory = new ConnectionFactory { HostName = "localhost" };

while (!stop.IsCancellationRequested)
{
    try
    {
        await using var connection = await factory.CreateConnectionAsync(stop.Token);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stop.Token);
        await channel.QueueDeclareAsync(TicketQueue.Name, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: stop.Token);
        await channel.BasicQosAsync(0, 1, false, stop.Token);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                var message = JsonSerializer.Deserialize<TicketMessage>(delivery.Body.Span);
                if (message is null || string.IsNullOrWhiteSpace(message.TicketId) ||
                    string.IsNullOrWhiteSpace(message.UnitName) || message.TicketCount < 1)
                    throw new JsonException("Phiếu không hợp lệ.");
                Console.WriteLine($"Mã phiếu: {message.TicketId} | Đơn vị: {message.UnitName} | Số vé: {message.TicketCount}");
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"JSON không hợp lệ: {ex.Message}");
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
            }
        };
        await channel.BasicConsumeAsync(TicketQueue.Name, autoAck: false, consumer: consumer,
            cancellationToken: stop.Token);
        Console.WriteLine($"Worker đang chờ trên {TicketQueue.Name}. Nhấn Ctrl+C để dừng.");
        await Task.Delay(Timeout.Infinite, stop.Token);
    }
    catch (OperationCanceledException) when (stop.IsCancellationRequested) { break; }
    catch (Exception ex)
    {
        Console.WriteLine($"Không kết nối được RabbitMQ: {ex.Message}. Thử lại sau 3 giây.");
        try { await Task.Delay(TimeSpan.FromSeconds(3), stop.Token); }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { break; }
    }
}
