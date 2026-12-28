using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

const string queueName = "conference.tickets";

var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

// Worker tự khai báo queue nên có thể khởi động trước dịch vụ gRPC.
await channel.QueueDeclareAsync(
    queue: queueName,
    durable: true,
    exclusive: false,
    autoDelete: false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, eventArgs) =>
{
    string json = Encoding.UTF8.GetString(eventArgs.Body.Span);

    try
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement ticket = document.RootElement;

        string ticketCode = ticket.GetProperty("ticketCode").GetString()
            ?? throw new JsonException("ticketCode bị null.");
        string unitName = ticket.GetProperty("unitName").GetString()
            ?? throw new JsonException("unitName bị null.");
        int ticketCount = ticket.GetProperty("ticketCount").GetInt32();

        Console.WriteLine($"Mã phiếu: {ticketCode} | Đơn vị: {unitName} | Số vé: {ticketCount}");

        // Chỉ xác nhận sau khi JSON hợp lệ và đã xử lý xong.
        await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
    }
    catch (Exception ex) when (
        ex is JsonException or
        InvalidOperationException or
        KeyNotFoundException or
        FormatException)
    {
        Console.WriteLine($"JSON không hợp lệ, từ chối phiếu: {ex.Message}");
        // Không đưa lại thông điệp lỗi vào queue để consumer tiếp tục nhận phiếu sau.
        await channel.BasicRejectAsync(eventArgs.DeliveryTag, requeue: false);
    }
};

await channel.BasicConsumeAsync(
    queue: queueName,
    autoAck: false,
    consumer: consumer);

Console.WriteLine($"Worker đang lắng nghe queue {queueName}. Nhấn Ctrl+C để dừng.");
await Task.Delay(Timeout.Infinite);
