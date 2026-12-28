using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// Luu y Bai 8 Buoc E1: trong container Linux, ten bien moi truong phan biet hoa thuong!
var hostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var retryOnStartup = string.Equals(
    Environment.GetEnvironmentVariable("RABBITMQ_RETRY_ON_STARTUP"),
    "true",
    StringComparison.OrdinalIgnoreCase);

Console.WriteLine($"{StudentInfo.Tag} Grading.Worker khoi dong tren may {Environment.MachineName}. RabbitMQ={hostName}");

var factory = new ConnectionFactory
{
    HostName = hostName,
    AutomaticRecoveryEnabled = true
};

IConnection connection;
if (!retryOnStartup)
{
    // Mac dinh (Bai 7 / PT4): ket noi truc tiep, nem ngoai le neu sai host -> Exited
    connection = await factory.CreateConnectionAsync($"Grading.Worker-{StudentInfo.Mssv}");
}
else
{
    // BT3: thu ket noi lai 6 lan voi backoff 1-2-4-8-16 s + jitter
    const int maxAttempts = 6;
    connection = null!;
    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            connection = await factory.CreateConnectionAsync($"Grading.Worker-{StudentInfo.Mssv}");
            if (attempt > 1)
                Console.WriteLine($"{StudentInfo.Tag} Ket noi RabbitMQ '{hostName}' thanh cong o lan thu {attempt}.");
            break;
        }
        catch when (attempt < maxAttempts)
        {
            var delaySec = Math.Pow(2, attempt - 1) + Random.Shared.NextDouble() * 0.6;
            Console.WriteLine($"{StudentInfo.Tag} Chua ket noi duoc RabbitMQ '{hostName}' (lan {attempt}/{maxAttempts}). Thu lai sau {delaySec:F1} s...");
            await Task.Delay(TimeSpan.FromSeconds(delaySec));
        }
    }
}

await using var _ = connection;
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: RabbitMqNames.GradingJobsQueue,
    durable: true,
    exclusive: false,
    autoDelete: false);

await channel.ExchangeDeclareAsync(
    exchange: RabbitMqNames.SubmissionEventsExchange,
    type: ExchangeType.Topic,
    durable: true);

await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
    var job = JsonSerializer.Deserialize<GradeSubmissionJob>(json);
    if (job is null)
    {
        await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
        return;
    }

    // Gia lap thoi gian cham bai ~2 giay
    await Task.Delay(TimeSpan.FromSeconds(2));

    var score = job.AnswerText.Length >= 30 ? 8 : 6;
    var gradedEvent = new SubmissionGradedEvent(
        EventId: Guid.NewGuid(),
        SubmissionId: job.SubmissionId,
        AssignmentId: job.AssignmentId,
        StudentId: job.StudentId,
        Score: score,
        Status: "Graded",
        Feedback: score >= 8 ? "Bai lam tot, trinh bay day du." : "Bai lam dat yeu cau co ban.",
        GradedAt: DateTimeOffset.Now);

    var evtBody = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(gradedEvent));
    var props = new BasicProperties { Persistent = true };

    await channel.BasicPublishAsync(
        exchange: RabbitMqNames.SubmissionEventsExchange,
        routingKey: RabbitMqNames.SubmissionGradedRoutingKey,
        mandatory: false,
        basicProperties: props,
        body: evtBody);

    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);

    Console.WriteLine(
        $"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da cham submission {job.SubmissionId}: score={score}. Da phat event {RabbitMqNames.SubmissionGradedRoutingKey}.");
};

await channel.BasicConsumeAsync(
    queue: RabbitMqNames.GradingJobsQueue,
    autoAck: false,
    consumer: consumer);

Console.WriteLine($"{StudentInfo.Tag} Grading.Worker dang cho job tu hang doi '{RabbitMqNames.GradingJobsQueue}'...");

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
AppDomain.CurrentDomain.ProcessExit += (_, _) => cts.Cancel();

try { await Task.Delay(Timeout.Infinite, cts.Token); }
catch (OperationCanceledException) { }

Console.WriteLine($"{StudentInfo.Tag} Grading.Worker dang dung. Tam biet!");
