using System.Text.Json;
using Conference.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

Console.OutputEncoding = System.Text.Encoding.UTF8;

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

var factory = BrokerSettings.CreateFactory();
try
{
    IConnection connection;
    while (true)
    {
        try
        {
            connection = await factory.CreateConnectionAsync(stop.Token);
            break;
        }
        catch (BrokerUnreachableException) when (!stop.IsCancellationRequested)
        {
            Console.WriteLine("Chưa kết nối được RabbitMQ. Thử lại sau 3 giây.");
            await Task.Delay(TimeSpan.FromSeconds(3), stop.Token);
        }
    }

    await using (connection)
    await using (var channel = await connection.CreateChannelAsync(cancellationToken: stop.Token))
    {
        await channel.QueueDeclareAsync(queue: TicketMessage.QueueName, durable: true,
            exclusive: false, autoDelete: false, arguments: null, cancellationToken: stop.Token);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            TicketMessage? ticket;
            try
            {
                ticket = JsonSerializer.Deserialize<TicketMessage>(delivery.Body.Span);
            }
            catch (JsonException)
            {
                Console.Error.WriteLine("JSON sai cú pháp. Từ chối thông điệp.");
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false);
                return;
            }

            if (ticket is null || string.IsNullOrWhiteSpace(ticket.TicketCode)
                || string.IsNullOrWhiteSpace(ticket.OrganizationName) || ticket.TicketCount < 1)
            {
                Console.Error.WriteLine("Thông tin phiếu không hợp lệ. Từ chối thông điệp.");
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false);
                return;
            }

            Console.WriteLine($"Mã phiếu: {ticket.TicketCode} | Đơn vị: {ticket.OrganizationName} | Số vé: {ticket.TicketCount}");
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };
        await channel.BasicConsumeAsync(queue: TicketMessage.QueueName, autoAck: false,
            consumer: consumer, cancellationToken: stop.Token);
        Console.WriteLine($"Worker đang nghe {TicketMessage.QueueName}. Nhấn Ctrl+C để dừng.");
        await Task.Delay(Timeout.Infinite, stop.Token);
    }
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    Console.WriteLine("Worker đã dừng.");
}
