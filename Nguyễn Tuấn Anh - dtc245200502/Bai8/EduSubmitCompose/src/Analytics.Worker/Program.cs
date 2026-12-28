using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// ===== Bai tap 4 (cong diem): Analytics.Worker lang nghe su kien submission.graded =====
// Khong sua Grading.Worker hay Notification.Api: chi bind them hang doi moi vao cung exchange.
var hostName = Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost";
var factory = new ConnectionFactory
{
    HostName = hostName,
    AutomaticRecoveryEnabled = true
};

// Co vong thu lai khoi dong (BT3 + BT4)
const int maxAttempts = 6;
IConnection connection = null!;
for (var attempt = 1; attempt <= maxAttempts; attempt++)
{
    try
    {
        connection = await factory.CreateConnectionAsync($"Analytics.Worker-{StudentInfo.Mssv}");
        if (attempt > 1)
            Console.WriteLine($"{StudentInfo.Tag} Analytics ket noi RabbitMQ '{hostName}' thanh cong o lan thu {attempt}.");
        break;
    }
    catch when (attempt < maxAttempts)
    {
        var delaySec = Math.Pow(2, attempt - 1) + Random.Shared.NextDouble() * 0.6;
        Console.WriteLine($"{StudentInfo.Tag} Analytics chua ket noi duoc RabbitMQ '{hostName}' (lan {attempt}/{maxAttempts}). Thu lai sau {delaySec:F1} s...");
        await Task.Delay(TimeSpan.FromSeconds(delaySec));
    }
}

await using var _ = connection;
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: RabbitMqNames.SubmissionEventsExchange,
    type: ExchangeType.Topic,
    durable: true);

await channel.QueueDeclareAsync(
    queue: RabbitMqNames.AnalyticsGradedQueue,
    durable: true,
    exclusive: false,
    autoDelete: false);

await channel.QueueBindAsync(
    queue: RabbitMqNames.AnalyticsGradedQueue,
    exchange: RabbitMqNames.SubmissionEventsExchange,
    routingKey: RabbitMqNames.SubmissionGradedRoutingKey);

var seenEvents = new ConcurrentDictionary<Guid, byte>();
var totalCount = 0;
var totalScore = 0L;

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
    var evt = JsonSerializer.Deserialize<SubmissionGradedEvent>(json);
    if (evt is not null && seenEvents.TryAdd(evt.EventId, 0))
    {
        var count = Interlocked.Increment(ref totalCount);
        var sum = Interlocked.Add(ref totalScore, evt.Score);
        var avg = (double)sum / count;

        Console.WriteLine(
            $"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Analytics: submission {evt.SubmissionId} score={evt.Score} | da cham {count} bai, diem TB {avg:F2}");
    }

    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(
    queue: RabbitMqNames.AnalyticsGradedQueue,
    autoAck: false,
    consumer: consumer);

Console.WriteLine($"{StudentInfo.Tag} Analytics.Worker dang nghe {RabbitMqNames.SubmissionGradedRoutingKey}");

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
AppDomain.CurrentDomain.ProcessExit += (_, _) => cts.Cancel();

try { await Task.Delay(Timeout.Infinite, cts.Token); }
catch (OperationCanceledException) { }
