using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// BT4 deliberately competes for grading jobs. Only run this on the lab queue.
if (!args.Contains("--bt4"))
{
    Console.WriteLine("Dung --bt4 de thu chia viec tren hang doi thuc hanh.");
    return;
}
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost"
};
await using var connection = await factory.CreateConnectionAsync("Notification.Worker");
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, true, false, false);
await channel.BasicQosAsync(0, 1, false);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    GradingJobMessage? job;
    try { job = JsonSerializer.Deserialize<GradingJobMessage>(ea.Body.Span); }
    catch (JsonException) { job = null; }
    if (job == null)
    {
        await channel.BasicNackAsync(ea.DeliveryTag, false, false);
        return;
    }
    Console.WriteLine($"[Notification] Ghi nhat ky: submission {job.SubmissionId} cua {job.StudentId}");
    await channel.BasicAckAsync(ea.DeliveryTag, false);
};
await channel.BasicConsumeAsync(MessagingNames.GradingQueue, false, consumer);
Console.WriteLine($"[Notification] Lang nghe {MessagingNames.GradingQueue}");
try { await Task.Delay(Timeout.Infinite, stop.Token); }
catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
