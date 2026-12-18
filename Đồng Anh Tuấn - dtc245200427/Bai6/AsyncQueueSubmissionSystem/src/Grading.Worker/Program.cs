using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var name = Environment.GetEnvironmentVariable("WORKER_NAME") ?? "W1";
var delay = int.Parse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS") ?? "2");
var prefetch = ushort.Parse(Environment.GetEnvironmentVariable("GRADING_PREFETCH") ?? "0");
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost"
};
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

await using var connection = await factory.CreateConnectionAsync($"Grading.Worker-{name}");
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false);
if (prefetch > 0)
    await channel.BasicQosAsync(0, prefetch, global: false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    GradingJobMessage? job;
    try
    {
        job = JsonSerializer.Deserialize<GradingJobMessage>(delivery.Body.Span);
    }
    catch (JsonException)
    {
        job = null;
    }

    if (job is null || job.AnswerText is null || string.IsNullOrWhiteSpace(job.StudentId) || job.SubmissionId <= 0)
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
        Log("JSON hong -> nack, requeue=false");
        return;
    }

    Log($"Nhan #{job.SubmissionId}{(delivery.Redelivered ? " GIAO LAI" : "")}, cham {delay}s...");
    int score = job.AnswerText.Length switch
    {
        >= 80 => 10,
        >= 40 => 8,
        >= 12 => 6,
        _ => 3
    };
    try
    {
        await Task.Delay(TimeSpan.FromSeconds(delay), stop.Token);
    }
    catch (OperationCanceledException) when (stop.IsCancellationRequested)
    {
        return; // Đóng kênh sẽ trả bài chưa ACK về hàng đợi.
    }
    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
    Log($"Da cham submission {job.SubmissionId}: score={score}, student={job.StudentId}, ACK");
};

await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer: consumer);
Log($"Dang nghe {MessagingNames.GradingQueue}, autoAck=false, prefetch={prefetch}. Ctrl+C de dung.");
try
{
    await Task.Delay(Timeout.InfiniteTimeSpan, stop.Token);
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    Log("Dong kenh.");
}

void Log(string text) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] [{name}] {text}");
