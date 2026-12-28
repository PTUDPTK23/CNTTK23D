using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var factory = new ConnectionFactory { HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost" };
await using var connection = await factory.CreateConnectionAsync($"Grading.Worker-{StudentInfo.Mssv}");
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false);
await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false);
var badRoute = args.Contains("--bad-route", StringComparer.OrdinalIgnoreCase);
var routingKey = badRoute ? "submission.grade" : MessagingNames.SubmissionGradedRoutingKey;
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    GradingJobMessage? job;
    try { job = JsonSerializer.Deserialize<GradingJobMessage>(delivery.Body.Span); }
    catch (JsonException) { job = null; }
    if (job is null)
    {
        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
        Console.WriteLine($"{StudentInfo.Tag} Job JSON hong -> nack, requeue=false");
        return;
    }

    await Task.Delay(TimeSpan.FromSeconds(2));
    var graded = new SubmissionGradedEvent(job.SubmissionId, job.AssignmentId, job.StudentId, 8, "Graded", DateTimeOffset.UtcNow);
    var body = JsonSerializer.SerializeToUtf8Bytes(graded);
    var properties = new BasicProperties { ContentType = "application/json", MessageId = $"submission-graded-{job.SubmissionId}", Type = nameof(SubmissionGradedEvent), Persistent = true };
    await channel.BasicPublishAsync(MessagingNames.SubmissionEventsExchange, routingKey, mandatory: false, properties, body);
    Console.WriteLine($"{StudentInfo.Tag} Da cham submission {job.SubmissionId}: score=8. Da phat event submission.graded.");
    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer);
Console.WriteLine($"{StudentInfo.Tag} Grading.Worker dang nghe {MessagingNames.GradingQueue}");
await Task.Delay(Timeout.InfiniteTimeSpan);
