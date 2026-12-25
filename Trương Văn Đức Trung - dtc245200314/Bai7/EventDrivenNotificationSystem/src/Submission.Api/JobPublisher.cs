using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using static EduSubmit.Contracts.MessagingNames;
using static EduSubmit.Contracts.StudentInfo;

public sealed class JobPublisher(IConfiguration config) : IAsyncDisposable
{
    readonly SemaphoreSlim gate = new(1, 1);
    readonly ConnectionFactory factory = new()
    {
        HostName = config["RabbitMQ:HostName"] ?? "localhost",
        ClientProvidedName = $"Submission.Api-{Mssv}",
        AutomaticRecoveryEnabled = false
    };
    IConnection? connection;

    async Task<IConnection> Connect(CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (connection is not { IsOpen: true })
            {
                if (connection != null) await connection.DisposeAsync();
                connection = await factory.CreateConnectionAsync(ct);
            }
            return connection;
        }
        finally { gate.Release(); }
    }

    public async Task Enqueue(GradingJobMessage job, CancellationToken ct)
    {
        var broker = await Connect(ct);
        await using var ch = await broker.CreateChannelAsync(new CreateChannelOptions(true, true), ct);
        await ch.QueueDeclareAsync(GradingQueue, true, false, false, cancellationToken: ct);
        await ch.ExchangeDeclareAsync(SubmissionEventsExchange, ExchangeType.Topic, true, false, cancellationToken: ct);

        var props = new BasicProperties
        {
            MessageId = job.SubmissionId.ToString(), Type = nameof(GradingJobMessage),
            ContentType = "application/json", Persistent = true
        };
        await ch.BasicPublishAsync("", GradingQueue, true, props, JsonSerializer.SerializeToUtf8Bytes(job), ct);

        // Job đã được xác nhận. Không yêu cầu người dùng nộp lại chỉ vì thống kê gặp lỗi.
        var received = new SubmissionReceivedEvent(job.SubmissionId, job.AssignmentId,
            job.StudentId, job.SubmittedAt);
        props.Type = nameof(SubmissionReceivedEvent);
        try
        {
            await ch.BasicPublishAsync(SubmissionEventsExchange, SubmissionReceivedRoutingKey, false,
                props, JsonSerializer.SerializeToUtf8Bytes(received), ct);
            Log($"Da phat {SubmissionReceivedRoutingKey} {job.SubmissionId}");
        }
        catch (Exception ex) when (ex is RabbitMQ.Client.Exceptions.RabbitMQClientException or IOException
            or TimeoutException or OperationCanceledException)
        {
            Log($"Job {job.SubmissionId} da gui, loi thong ke: {ex.GetType().Name}");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (connection != null) await connection.DisposeAsync();
        gate.Dispose();
    }
}
