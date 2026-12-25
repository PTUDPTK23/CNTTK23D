using Bai7.Common;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

using var stopping = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stopping.Cancel(); };

await using var connection = await Broker.ConnectAsync("Analytics.Worker", stopping.Token);
await using var channel = await connection.CreateChannelAsync(cancellationToken: stopping.Token);
await Broker.BindAsync(channel, MessagingNames.SubmissionEventsExchange, MessagingNames.AnalyticsQueue,
    "submission.*", stopping.Token);
await channel.BasicQosAsync(0, 1, global: false, stopping.Token);

var received = new HashSet<Guid>();
var graded = new HashSet<Guid>();
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, delivery) =>
{
    switch (delivery.RoutingKey)
    {
        case MessagingNames.SubmissionReceivedRoutingKey
            when Broker.Read<SubmissionReceivedEvent>(delivery.Body) is { } accepted && accepted.EventId != Guid.Empty:
            if (received.Add(accepted.EventId))
                Print(delivery.RoutingKey, accepted.SubmissionId);
            break;
        case MessagingNames.SubmissionGradedRoutingKey
            when Broker.Read<SubmissionGradedEvent>(delivery.Body) is { } result && result.EventId != Guid.Empty:
            if (graded.Add(result.EventId))
                Print(delivery.RoutingKey, result.SubmissionId);
            break;
        default:
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
            return;
    }
    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(MessagingNames.AnalyticsQueue, autoAck: false, consumer: consumer,
    cancellationToken: stopping.Token);
Console.WriteLine($"{StudentInfo.Tag} Analytics.Worker dang nghe submission.received + submission.graded");

try
{
    await Task.Delay(Timeout.InfiniteTimeSpan, stopping.Token);
}
catch (OperationCanceledException) when (stopping.IsCancellationRequested)
{
}

void Print(string key, int id) =>
    Console.WriteLine($"{StudentInfo.Tag} {key} submission {id}. Thong ke: da nhan {received.Count} bai, da cham {graded.Count} bai.");
