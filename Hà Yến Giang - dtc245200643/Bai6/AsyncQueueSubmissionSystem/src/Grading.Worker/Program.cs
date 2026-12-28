
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var rabbitMqHostName =
    Environment.GetEnvironmentVariable("RabbitMQ__HostName")
    ?? "localhost";

var factory = new ConnectionFactory
{
    HostName = rabbitMqHostName
};

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: MessagingNames.GradingQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

var consumer = new AsyncEventingBasicConsumer(channel);

consumer.ReceivedAsync += async (_, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.Span);

    var job = JsonSerializer.Deserialize<GradingJobMessage>(json);

    if (job is null)
    {
        Console.WriteLine("Thong diep khong hop le, loai bo.");
        await channel.BasicNackAsync(
            ea.DeliveryTag,
            multiple: false,
            requeue: false);
        return;
    }

    var score = Grade(job.AnswerText);

    await Task.Delay(TimeSpan.FromSeconds(2));

    Console.WriteLine(
        $"Da cham submission {job.SubmissionId}: " +
        $"score={score}, student={job.StudentId}, " +
        $"assignment={job.AssignmentId}");

    await channel.BasicAckAsync(
        ea.DeliveryTag,
        multiple: false);
};

await channel.BasicConsumeAsync(
    queue: MessagingNames.GradingQueue,
    autoAck: false,
    consumer: consumer);

Console.WriteLine("Grading.Worker dang cho bai nop...");

await Task.Delay(Timeout.InfiniteTimeSpan);

static int Grade(string answerText)
{
    var length = answerText?.Length ?? 0;

    if (length >= 80) return 10;
    if (length >= 40) return 8;
    if (length >= 12) return 6;

    return 3;
}
