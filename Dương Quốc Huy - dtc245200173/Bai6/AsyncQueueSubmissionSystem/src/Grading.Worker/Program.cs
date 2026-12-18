using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var worker = Environment.GetEnvironmentVariable("WORKER_NAME") ?? args.FirstOrDefault() ?? "W1";
var seconds = int.TryParse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS"), out var delay) ? delay : 2;
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
var factory = new ConnectionFactory { HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost" };
await using var connection = await factory.CreateConnectionAsync(stop.Token);
await using var channel = await connection.CreateChannelAsync(cancellationToken: stop.Token);
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, true, false, false, cancellationToken: stop.Token);
await channel.BasicQosAsync(0, 1, false, stop.Token);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    try
    {
        var job = JsonSerializer.Deserialize<GradingJobMessage>(delivery.Body.Span)
            ?? throw new JsonException("Empty job");
        Console.WriteLine($"[{worker}] Nhan #{job.SubmissionId}, student={job.StudentId}, priority={job.Priority} {(delivery.Redelivered ? "GIAO LAI" : "")}");
        if (string.IsNullOrWhiteSpace(job.AnswerText))
        {
            Console.WriteLine($"[{worker}] LOI: answerText rong; chua ACK (Unacked).");
            return;
        }
        await Task.Delay(TimeSpan.FromSeconds(seconds), stop.Token);
        var score = job.AnswerText.Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
        await channel.BasicAckAsync(delivery.DeliveryTag, false);
        Console.WriteLine($"[{worker}] Da cham submission {job.SubmissionId}: score={score}, student={job.StudentId}; ACK");
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"[{worker}] JSON hong: {ex.Message}");
        await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
    }
    catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
};
await channel.BasicConsumeAsync(MessagingNames.GradingQueue, false, consumer, cancellationToken: stop.Token);
Console.WriteLine($"[{worker}] Grading.Worker dang lang nghe hang doi {MessagingNames.GradingQueue}.");
try { await Task.Delay(Timeout.Infinite, stop.Token); }
catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
