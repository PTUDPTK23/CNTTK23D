using System.Globalization;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var host = Environment.GetEnvironmentVariable("RabbitMQ_HostName") ?? "localhost";
var factory = new ConnectionFactory { HostName = host, ClientProvidedName = $"Grading.Worker-{StudentInfo.Mssv}" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false);
await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange, ExchangeType.Topic, durable: true, autoDelete: false);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    GradingJobMessage? job;
    try { job = JsonSerializer.Deserialize<GradingJobMessage>(Encoding.UTF8.GetString(ea.Body.Span)); } catch (JsonException) { job = null; }
    if (job is null) { await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false); return; }
    var score = Grade(job.AnswerText);
    await Task.Delay(TimeSpan.FromSeconds(2));
    var evt = new SubmissionGradedEvent(job.SubmissionId, job.AssignmentId, job.StudentId, score, "Graded", DateTimeOffset.UtcNow);
    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
    var props = new BasicProperties { ContentType = "application/json", MessageId = job.SubmissionId.ToString(CultureInfo.InvariantCulture), Type = nameof(SubmissionGradedEvent), Persistent = true };
    await channel.BasicPublishAsync(MessagingNames.SubmissionEventsExchange, MessagingNames.SubmissionGradedRoutingKey, false, props, body);
    Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da cham submission {job.SubmissionId}: score={score}. Da phat event submission.graded.");
    await channel.BasicAckAsync(ea.DeliveryTag, false);
};
await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer);
Console.WriteLine($"{StudentInfo.Tag} Grading.Worker dang nghe job va se phat event submission.graded.");
Console.WriteLine($"{StudentInfo.Tag} Nhan Ctrl+C de dung worker.");
await Task.Delay(Timeout.InfiniteTimeSpan);

static int Grade(string answerText) => answerText.Trim().Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
