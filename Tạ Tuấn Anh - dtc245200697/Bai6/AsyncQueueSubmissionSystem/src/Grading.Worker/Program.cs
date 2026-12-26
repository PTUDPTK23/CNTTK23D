using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";
var factory = new ConnectionFactory { HostName = hostName };
await using var connection = await factory.CreateConnectionAsync("Grading.Worker");
await using var channel = await connection.CreateChannelAsync();
using var cancellationTokenSource = new CancellationTokenSource();
var gradingDelaySeconds = int.TryParse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS"), out var configuredDelay)
    ? Math.Clamp(configuredDelay, 1, 60)
    : 2;

await channel.QueueDeclareAsync(
    queue: MessagingNames.GradingQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, eventArgs) =>
{
    try
    {
        var json = Encoding.UTF8.GetString(eventArgs.Body.Span);
        var job = JsonSerializer.Deserialize<GradingJobMessage>(json);
        if (job is null)
        {
            Console.WriteLine("Thong diep rong; nack requeue=false.");
            await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false);
            return;
        }

        var redelivery = eventArgs.Redelivered ? " (GIAO LAI)" : string.Empty;
        Console.WriteLine($"Nhan submission {job.SubmissionId}{redelivery}.");

        if (string.IsNullOrWhiteSpace(job.AnswerText))
        {
            Console.WriteLine("Loi: answerText bi thieu; message van Unacked de kiem tra PT1.");
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationTokenSource.Token);
            return;
        }

        var score = Grade(job.AnswerText);
        await Task.Delay(TimeSpan.FromSeconds(gradingDelaySeconds));
        Console.WriteLine($"Da cham submission {job.SubmissionId}: score={score}, student={job.StudentId}");
        await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
    }
    catch (OperationCanceledException) when (cancellationTokenSource.IsCancellationRequested)
    {
        // Closing the worker releases the unacknowledged delivery back to RabbitMQ.
    }
    catch (Exception exception)
    {
        Console.WriteLine($"Loi xu ly message: {exception.Message}; nack requeue=true.");
        await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: true);
    }
};

await channel.BasicConsumeAsync(
    queue: MessagingNames.GradingQueue,
    autoAck: false,
    consumer: consumer);

Console.WriteLine($"Grading.Worker dang lang nghe hang doi {MessagingNames.GradingQueue}.");
Console.WriteLine("Nhan Ctrl+C de dung worker.");
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellationTokenSource.Cancel();
};
try
{
    await Task.Delay(Timeout.InfiniteTimeSpan, cancellationTokenSource.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("Worker dang dung.");
}

static int Grade(string answerText) => answerText.Length switch
{
    >= 80 => 10,
    >= 40 => 8,
    >= 12 => 6,
    _ => 3
};
