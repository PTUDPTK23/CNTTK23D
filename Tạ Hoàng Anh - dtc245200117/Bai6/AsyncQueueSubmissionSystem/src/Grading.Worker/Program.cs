using System.Net.Http.Json;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName");
if (string.IsNullOrWhiteSpace(hostName))
{
    hostName = "localhost";
}

var apiBaseUrl = Environment.GetEnvironmentVariable("SubmissionApi__BaseUrl");
if (string.IsNullOrWhiteSpace(apiBaseUrl))
{
    apiBaseUrl = "http://localhost:5000";
}

var workerName = Environment.GetEnvironmentVariable("WORKER_NAME");
if (string.IsNullOrWhiteSpace(workerName))
{
    workerName = "W1";
}

var delaySeconds = int.TryParse(Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS"), out var configuredDelaySeconds)
    && configuredDelaySeconds >= 0
        ? configuredDelaySeconds
        : 2;

using var httpClient = new HttpClient
{
    BaseAddress = new Uri(apiBaseUrl.TrimEnd('/'))
};

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

var factory = new ConnectionFactory
{
    HostName = hostName
};

await using var connection = await factory.CreateConnectionAsync(cts.Token);
await using var channel = await connection.CreateChannelAsync(cancellationToken: cts.Token);

await channel.QueueDeclareAsync(
    queue: MessagingNames.GradingQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null,
    cancellationToken: cts.Token);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    GradingJobMessage? job = null;
    try
    {
        job = JsonSerializer.Deserialize<GradingJobMessage>(ea.Body.Span);
    }
    catch (JsonException)
    {
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: cts.Token);
        return;
    }

    if (job is null ||
        job.SubmissionId <= 0 ||
        job.AssignmentId <= 0 ||
        string.IsNullOrWhiteSpace(job.StudentId) ||
        string.IsNullOrWhiteSpace(job.AnswerText))
    {
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: cts.Token);
        return;
    }

    if (ea.Redelivered)
    {
        Console.WriteLine(
            $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss}] [{workerName}] GIAO LAI submission {job.SubmissionId}");
    }

    var trimmedLength = job.AnswerText.Trim().Length;
    var score = trimmedLength switch
    {
        >= 80 => 10,
        >= 40 => 8,
        >= 12 => 6,
        _ => 3
    };

    try
    {
        await Task.Delay(TimeSpan.FromSeconds(delaySeconds), cts.Token);
    }
    catch (OperationCanceledException) when (cts.IsCancellationRequested)
    {
        return;
    }

    try
    {
        var response = await httpClient.PutAsJsonAsync(
            $"/api/submissions/{job.SubmissionId}/result",
            new SubmissionResultRequest("Graded", score),
            cts.Token);

        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine(
                $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss}] Callback failed for submission {job.SubmissionId}: {(int)response.StatusCode} {response.ReasonPhrase}");
            await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: cts.Token);
            return;
        }
    }
    catch (OperationCanceledException) when (cts.IsCancellationRequested)
    {
        return;
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        Console.WriteLine(
            $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss}] Callback error for submission {job.SubmissionId}: {ex.Message}");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: cts.Token);
        return;
    }

    Console.WriteLine(
        $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss}] [{workerName}] Da cham submission {job.SubmissionId}: score={score}, priority={job.Priority}, student={job.StudentId}");

    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: cts.Token);
};

await channel.BasicQosAsync(
    prefetchSize: 0,
    prefetchCount: 1,
    global: false,
    cancellationToken: cts.Token);

await channel.BasicConsumeAsync(
    queue: MessagingNames.GradingQueue,
    autoAck: false,
    consumer: consumer,
    cancellationToken: cts.Token);

Console.WriteLine($"[{workerName}] Grading.Worker listening on '{MessagingNames.GradingQueue}' (host: {hostName}, delay: {delaySeconds}s). Press Ctrl+C to exit.");

try
{
    await Task.Delay(Timeout.Infinite, cts.Token);
}
catch (OperationCanceledException) when (cts.IsCancellationRequested)
{
    // Graceful shutdown on Ctrl+C
}
