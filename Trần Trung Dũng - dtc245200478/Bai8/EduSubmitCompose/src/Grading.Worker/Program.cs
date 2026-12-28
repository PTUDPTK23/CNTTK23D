using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost",
    ClientProvidedName = $"Grading.Worker-{StudentInfo.Mssv}"
};
await using var connection = await ConnectAsync(factory);
await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true));
await channel.QueueDeclareAsync(MessagingNames.GradingQueue, durable: true, exclusive: false, autoDelete: false);
await channel.BasicQosAsync(0, prefetchCount: 1, global: false);
await channel.ExchangeDeclareAsync(MessagingNames.SubmissionEventsExchange,
    ExchangeType.Topic, durable: true, autoDelete: false);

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

    if (job is null || job.SubmissionId <= 0 || string.IsNullOrWhiteSpace(job.AnswerText))
    {
        StudentInfo.Log("Tu choi job khong hop le");
        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    StudentInfo.Log($"Nhan job {job.SubmissionId} (redelivered={delivery.Redelivered})");
    await Task.Delay(TimeSpan.FromSeconds(2));
    int score = job.AnswerText.Trim().Length switch
    {
        >= 80 => 10,
        >= 40 => 8,
        >= 12 => 6,
        _ => 3
    };
    StudentInfo.Log($"Da cham submission {job.SubmissionId}: score={score}");

    var result = new SubmissionGradedEvent(job.SubmissionId, job.AssignmentId,
        job.StudentId, score, "Graded", DateTimeOffset.UtcNow);
    var properties = new BasicProperties
    {
        ContentType = "application/json", Persistent = true,
        Type = MessagingNames.SubmissionGradedRoutingKey,
        MessageId = $"graded-{job.SubmissionId}-{job.SubmittedAt.UtcTicks}"
    };
    try
    {
        // Chờ broker xác nhận đã nhận sự kiện trước khi ack job.
        await channel.BasicPublishAsync(MessagingNames.SubmissionEventsExchange,
            routingKey: MessagingNames.SubmissionGradedRoutingKey, mandatory: false,
            basicProperties: properties, body: JsonSerializer.SerializeToUtf8Bytes(result));
        StudentInfo.Log($"Da phat event {properties.Type}");
    }
    catch (Exception ex)
    {
        StudentInfo.Log($"Loi phat su kien: {ex.Message}");
        if (channel.IsOpen)
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
        return;
    }

    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
    StudentInfo.Log($"Ack job {job.SubmissionId}");
};
await channel.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer: consumer);
StudentInfo.Log($"Grading.Worker dang nghe {MessagingNames.GradingQueue}");
await Task.Delay(Timeout.InfiniteTimeSpan);

static async Task<IConnection> ConnectAsync(ConnectionFactory factory)
{
    var enabled = Environment.GetEnvironmentVariable("Resilience__Enabled") == "true";
    int limit = enabled ? 6 : 1;
    for (int attempt = 1; ; attempt++)
    {
        try
        {
            var connection = await factory.CreateConnectionAsync();
            StudentInfo.Log($"Ket noi RabbitMQ '{factory.HostName}' thanh cong lan {attempt}.");
            return connection;
        }
        catch (RabbitMQ.Client.Exceptions.BrokerUnreachableException) when (attempt < limit)
        {
            double seconds = Math.Min(8, 1 << (attempt - 1)) + Random.Shared.NextDouble() * 0.5;
            StudentInfo.Log($"Chua ket noi duoc RabbitMQ '{factory.HostName}' ({attempt}/{limit}). Thu lai sau {seconds:F1} s.");
            await Task.Delay(TimeSpan.FromSeconds(seconds));
        }
    }
}
