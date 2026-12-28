using Bai7.Common;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

var routingKey = Environment.GetEnvironmentVariable("BAI7_GRADED_ROUTING_KEY")
    ?? MessagingNames.SubmissionGradedRoutingKey;

using var stopping = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stopping.Cancel(); };

await using var connection = await ConnectWithRetryAsync(stopping.Token);
await using var jobs = await connection.CreateChannelAsync(cancellationToken: stopping.Token);
await using var publisher = await Broker.OpenPublisherAsync(connection, stopping.Token);

await Broker.DeclareQueueAsync(jobs, MessagingNames.GradingQueue, stopping.Token);
await Broker.DeclareTopicAsync(publisher, MessagingNames.SubmissionEventsExchange, stopping.Token);
await jobs.BasicQosAsync(0, 1, global: false, stopping.Token);

var consumer = new AsyncEventingBasicConsumer(jobs);
consumer.ReceivedAsync += async (_, delivery) =>
{
    var job = Broker.Read<GradingJobMessage>(delivery.Body);
    if (job is null || job.JobId == Guid.Empty || job.SubmissionId < 1 || string.IsNullOrWhiteSpace(job.AnswerText))
    {
        await jobs.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    try
    {
        await Task.Delay(TimeSpan.FromSeconds(2), stopping.Token);
        var score = job.AnswerText.Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
        var graded = new SubmissionGradedEvent(job.SubmissionId, job.AssignmentId, job.StudentId, score,
            "Graded", DateTimeOffset.UtcNow, job.JobId);
        await Broker.PublishAsync(publisher, MessagingNames.SubmissionEventsExchange, routingKey,
            graded.EventId.ToString("N"), graded, ct: stopping.Token);
        await jobs.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        Console.WriteLine($"{StudentInfo.Tag} Da cham submission {job.SubmissionId}: score={score}. Da phat event {routingKey}.");
    }
    catch (OperationCanceledException) when (stopping.IsCancellationRequested)
    {
        // The broker requeues any unacknowledged delivery when this channel closes.
    }
    catch (Exception e) when (e is IOException or RabbitMQClientException or TimeoutException)
    {
        Console.Error.WriteLine($"{StudentInfo.Tag} Loi xu ly {job.SubmissionId}: {e.Message}");
        if (jobs.IsOpen && !stopping.IsCancellationRequested)
            await jobs.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
    }
};

await jobs.BasicConsumeAsync(MessagingNames.GradingQueue, autoAck: false, consumer: consumer,
    cancellationToken: stopping.Token);
Console.WriteLine($"{StudentInfo.Tag} Grading.Worker dang lang nghe {MessagingNames.GradingQueue}, routingKey={routingKey}");

try
{
    await Task.Delay(Timeout.InfiniteTimeSpan, stopping.Token);
}
catch (OperationCanceledException) when (stopping.IsCancellationRequested)
{
}

static async Task<IConnection> ConnectWithRetryAsync(CancellationToken cancellationToken)
{
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            return await Broker.ConnectAsync("Grading.Worker", cancellationToken);
        }
        catch (Exception error) when (attempt < 5 && !cancellationToken.IsCancellationRequested)
        {
            var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt - 1)) +
                TimeSpan.FromMilliseconds(Random.Shared.Next(0, 501));
            Console.Error.WriteLine($"{StudentInfo.Tag} RabbitMQ chua san sang (lan {attempt}/5, {error.GetType().Name}); thu lai sau {delay.TotalMilliseconds:0} ms.");
            await Task.Delay(delay, cancellationToken);
        }
    }
}
