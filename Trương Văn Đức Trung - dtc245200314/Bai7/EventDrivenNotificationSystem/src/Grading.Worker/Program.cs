using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using static EduSubmit.Contracts.MessagingNames;
using static EduSubmit.Contracts.StudentInfo;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"Grading.Worker-{Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var input = await connection.CreateChannelAsync();
await using var output = await connection.CreateChannelAsync(new CreateChannelOptions(true, true));
await input.QueueDeclareAsync(GradingQueue, true, false, false);
await input.BasicQosAsync(0, 1, false);
await output.ExchangeDeclareAsync(SubmissionEventsExchange, ExchangeType.Topic, true, false);
var consumer = new AsyncEventingBasicConsumer(input);
consumer.ReceivedAsync += async (_, delivery) =>
{
    GradingJobMessage? job;
    try { job = JsonSerializer.Deserialize<GradingJobMessage>(delivery.Body.Span); }
    catch (JsonException) { job = null; }
    if (job is null || job.SubmissionId <= 0 || string.IsNullOrWhiteSpace(job.AnswerText)
        || string.IsNullOrWhiteSpace(job.StudentId))
    {
        Log("Job khong hop le, nack requeue=false");
        await input.BasicNackAsync(delivery.DeliveryTag, false, false);
        return;
    }

    try
    {
        Log($"Nhan submission {job.SubmissionId}, dang cham...");
        await Task.Delay(2000, stop.Token);
        int score = job.AnswerText.Trim().Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
        var graded = new SubmissionGradedEvent(job.SubmissionId, job.AssignmentId,
            job.StudentId, score, "Graded", DateTimeOffset.UtcNow);
        var headers = new BasicProperties
        {
            MessageId = graded.SubmissionId.ToString(), Type = nameof(SubmissionGradedEvent),
            ContentType = "application/json", Persistent = true
        };
        const string routingKey = SubmissionGradedRoutingKey;
        // Chờ broker xác nhận sự kiện trước khi ack công việc.
        await output.BasicPublishAsync(SubmissionEventsExchange, routingKey, false, headers,
            JsonSerializer.SerializeToUtf8Bytes(graded), stop.Token);
        Log($"Da cham submission {job.SubmissionId}: score={score}. Da phat event {routingKey}.");
        await input.BasicAckAsync(delivery.DeliveryTag, false);
    }
    catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
    catch (Exception ex) when (ex is RabbitMQClientException or IOException or TimeoutException)
    {
        Log($"Loi phat {job.SubmissionId}: {ex.GetType().Name}. Thu lai sau 3 giay.");
        await Task.Delay(3000, stop.Token);
        if (input.IsOpen) await input.BasicNackAsync(delivery.DeliveryTag, false, true);
    }
};
await input.BasicConsumeAsync(GradingQueue, false, consumer);
Log($"Grading.Worker dang nghe {GradingQueue}");
try { await Task.Delay(Timeout.Infinite, stop.Token); }
catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
