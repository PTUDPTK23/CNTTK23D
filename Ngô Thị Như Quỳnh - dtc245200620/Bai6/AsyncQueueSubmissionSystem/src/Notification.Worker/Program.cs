using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

Console.OutputEncoding = System.Text.Encoding.UTF8;
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost"
};
await using var connection = await factory.CreateConnectionAsync("Notification.Worker-BT4", stop.Token);
await using var channel = await connection.CreateChannelAsync(cancellationToken: stop.Token);
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false,
    autoDelete: false, cancellationToken: stop.Token);
await channel.BasicQosAsync(0, 1, false, stop.Token);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    GradingJobMessage? job;
    try { job = JsonSerializer.Deserialize<GradingJobMessage>(delivery.Body.Span); }
    catch (JsonException) { job = null; }
    if (job is null)
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, false, requeue: false);
        return;
    }
    await channel.BasicAckAsync(delivery.DeliveryTag, false, stop.Token);
    Console.WriteLine($"[Notification] Ghi nhật ký #{job.SubmissionId}; không chấm, đã ack.");
};

await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer, stop.Token);
Console.WriteLine($"Notification.Worker đang nghe {MessagingNames.GradingQueue} (prefetch=1)");
try { await Task.Delay(Timeout.Infinite, stop.Token); }
catch (OperationCanceledException) when (stop.IsCancellationRequested) { }