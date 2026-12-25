using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using static EduSubmit.Contracts.MessagingNames;
using static EduSubmit.Contracts.StudentInfo;
using RabbitMQ.Client.Events;

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"Analytics.Worker-{Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(SubmissionEventsExchange, ExchangeType.Topic, true, false);
await channel.QueueDeclareAsync(AnalyticsQueue, true, false, false);
foreach (var key in new[] { SubmissionReceivedRoutingKey, SubmissionGradedRoutingKey })
    await channel.QueueBindAsync(AnalyticsQueue, SubmissionEventsExchange, key);
await channel.BasicQosAsync(0, 1, false);

// Cùng mã bài có thể xuất hiện ở cả hai loại sự kiện.
var received = new HashSet<int>();
var graded = new HashSet<int>();
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    try
    {
        var (id, ids) = ea.RoutingKey switch
        {
            SubmissionReceivedRoutingKey => (JsonSerializer.Deserialize<SubmissionReceivedEvent>(ea.Body.Span)?.SubmissionId, received),
            SubmissionGradedRoutingKey => (JsonSerializer.Deserialize<SubmissionGradedEvent>(ea.Body.Span)?.SubmissionId, graded),
            _ => throw new JsonException()
        };
        if (id is null or <= 0) throw new JsonException();
        var added = ids.Add(id.Value);
        Log($"{ea.RoutingKey} submission={id}" + (added ? "" : " (trung lap)"));
        Log($"Thong ke: da nhan {received.Count} bai, da cham {graded.Count} bai");
        await channel.BasicAckAsync(ea.DeliveryTag, false);
    }
    catch (JsonException)
    {
        Log("Su kien khong hop le, nack requeue=false");
        await channel.BasicNackAsync(ea.DeliveryTag, false, false);
    }
};
await channel.BasicConsumeAsync(AnalyticsQueue, false, consumer);
Log($"Analytics.Worker dang nghe {SubmissionReceivedRoutingKey} + {SubmissionGradedRoutingKey}");
try { await Task.Delay(Timeout.Infinite, stop.Token); }
catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
