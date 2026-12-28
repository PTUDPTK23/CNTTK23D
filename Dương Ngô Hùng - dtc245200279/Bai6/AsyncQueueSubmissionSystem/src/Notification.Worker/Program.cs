using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// BT4: dich vu thong bao nghe CUNG hang doi voi Grading.Worker de quan sat: hai ben chia nhau, khong cung nhan.
var factory = new ConnectionFactory { HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost" };
await using var connection = await factory.CreateConnectionAsync("Notification.Worker");
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false, arguments: null);
await channel.BasicQosAsync(0, 1, false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    var job = JsonSerializer.Deserialize<GradingJobMessage>(Encoding.UTF8.GetString(ea.Body.Span));
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [Notification] Ghi nhat ky: submission {job?.SubmissionId} cua {job?.StudentId}");
    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);   // ack -> broker xoa, Grading.Worker khong bao gio thay bai nay
};
await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer: consumer);
Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [Notification] Dang nghe CUNG hang doi {MessagingNames.GradingQueue}...");
await Task.Delay(Timeout.InfiniteTimeSpan);
