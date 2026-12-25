using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost",
    ClientProvidedName = $"Grading.Worker-{StudentInfo.Mssv}",
    AutomaticRecoveryEnabled = true
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false);
await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false);
await channel.BasicQosAsync(0, 1, false);
var routingKey = Environment.GetEnvironmentVariable("GRADING_ROUTING_KEY") ?? MessagingNames.SubmissionGradedRoutingKey;
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    GradingJobMessage? job;
    try
    {
        job = JsonSerializer.Deserialize<GradingJobMessage>(Encoding.UTF8.GetString(delivery.Body.Span));
        if (job is null || string.IsNullOrWhiteSpace(job.AnswerText)) throw new JsonException("Invalid job");
    }
    catch (JsonException)
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, false, false);
        return;
    }
    try
    {
        await Task.Delay(2000);
        var score = Grade(job.AnswerText);
        var evt = new SubmissionGradedEvent(job.SubmissionId, job.AssignmentId, job.StudentId, score, "Graded", DateTimeOffset.UtcNow);
        var props = new BasicProperties { ContentType = "application/json", MessageId = job.SubmissionId.ToString(),
            Type = nameof(SubmissionGradedEvent), Persistent = true };
        await channel.BasicPublishAsync(MessagingNames.SubmissionEventsExchange, routingKey, false, props,
            Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt)));
        Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da cham submission {job.SubmissionId}: score={score}. Da phat event {routingKey}.");
        // Publish the result before acknowledging the job so a failed publish can be retried.
        await channel.BasicAckAsync(delivery.DeliveryTag, false);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"{StudentInfo.Tag} Loi xu ly: {ex.Message}");
        await channel.BasicNackAsync(delivery.DeliveryTag, false, true);
    }
};
await channel.BasicConsumeAsync(MessagingNames.GradingQueue, false, consumer);
Console.WriteLine($"{StudentInfo.Tag} Grading.Worker dang nghe {MessagingNames.GradingQueue}.");
await Task.Delay(Timeout.InfiniteTimeSpan);

static int Grade(string text) => text.Trim().Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };

