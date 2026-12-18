using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// BT4: co y lang nghe CUNG queue de quan sat competing consumers.
// Day chi la thi nghiem; khong dung Notification.Worker cho luong cham that.
var host = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
var factory = new ConnectionFactory { HostName = host, ClientProvidedName = "Notification.Worker" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false);
await channel.BasicQosAsync(0, 1, false);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    GradingJobMessage? job;
    try
    {
        job = JsonSerializer.Deserialize<GradingJobMessage>(ea.Body.Span);
        if (job is null) throw new JsonException();
    }
    catch (JsonException)
    {
        await channel.BasicNackAsync(ea.DeliveryTag, false, false);
        return;
    }
    Console.WriteLine($"[Notification] Ghi nhat ky: submission {job.SubmissionId} cua {job.StudentId} (khong cham)");
    await channel.BasicAckAsync(ea.DeliveryTag, false);
};
await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer: consumer);
Console.WriteLine("BT4: Notification.Worker dang nghe CUNG edusubmit.grading.jobs. Ctrl+C de dung.");
try { await Task.Delay(Timeout.Infinite, stop.Token); }
catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
