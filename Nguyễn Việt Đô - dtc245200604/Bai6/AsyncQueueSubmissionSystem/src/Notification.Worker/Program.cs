using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

using var stopping = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stopping.Cancel(); };
var ct = stopping.Token;
var host = Environment.GetEnvironmentVariable("RabbitMQ__HostName")
    ?? Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var queue = Environment.GetEnvironmentVariable("RabbitMQ__QueueName")
    ?? Environment.GetEnvironmentVariable("RabbitMq__QueueName") ?? MessagingNames.GradingQueue;

try
{
    var factory = new ConnectionFactory { HostName = host };
    await using var connection = await factory.CreateConnectionAsync(ct);
    await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
    await channel.QueueDeclareAsync(queue, durable: true, exclusive: false,
        autoDelete: false, arguments: null, cancellationToken: ct);
    await channel.BasicQosAsync(0, 1, false, ct);
    var consumer = new AsyncEventingBasicConsumer(channel);
    consumer.ReceivedAsync += async (_, ea) =>
    {
        try
        {
            GradingJobMessage? job;
            try { job = JsonSerializer.Deserialize<GradingJobMessage>(ea.Body.Span); }
            catch (JsonException)
            {
                Console.WriteLine("[Notification] Bo thong diep khong hop le (JSON).");
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false, cancellationToken: ct);
                return;
            }
            if (job is null || job.AnswerText is null || string.IsNullOrWhiteSpace(job.StudentId)
                || job.Priority is < 1 or > 3)
            {
                Console.WriteLine("[Notification] Bo thong diep khong hop le (du lieu).");
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false, cancellationToken: ct);
                return;
            }
            // Cung queue nen chi MOT worker nhan moi bai, khong phai phat cho tat ca.
            Console.WriteLine($"[Notification] Ghi nhat ky: submission {job.SubmissionId} cua {job.StudentId}, priority={job.Priority}");
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
    };
    var consumerTag = await channel.BasicConsumeAsync(queue, autoAck: false, consumer: consumer, cancellationToken: ct);
    Console.WriteLine($"[Notification] Dang lang nghe {queue}. Nhan Ctrl+C de dung.");
    try { await Task.Delay(Timeout.InfiniteTimeSpan, ct); }
    catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
    await channel.BasicCancelAsync(consumerTag, noWait: false);
    Console.WriteLine("[Notification] Da dung worker.");
}
catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
