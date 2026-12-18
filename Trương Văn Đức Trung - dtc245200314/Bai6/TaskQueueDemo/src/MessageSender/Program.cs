using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

bool malformed = args.FirstOrDefault() == "hong";
int count = 5, priority = 1;
if ((args.Length > 0 && !malformed && (!int.TryParse(args[0], out count) || count < 1)) ||
    (args.Length > 2 && (!int.TryParse(args[2], out priority) || priority is < 1 or > 3)))
{
    Console.Error.WriteLine("MessageSender [so viec > 0] [ten viec] [uu tien 1..3] | hong");
    return 2;
}

string name = args.ElementAtOrDefault(1) ?? "Cham bai";
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    RequestedConnectionTimeout = TimeSpan.FromSeconds(4)
};
try
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
    var ct = timeout.Token;
    await using var connection = await factory.CreateConnectionAsync("MessageSender", ct);
    await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true), ct);
    await channel.QueueDeclareAsync(QueueNames.TaskQueue, true, false, false, cancellationToken: ct);
    if (malformed) count = 1;
    for (var i = 1; i <= count; i++)
    {
        var task = new TaskMessage($"TASK-{i:0000}", $"{name} {i}", priority, DateTimeOffset.UtcNow);
        var body = malformed ? "{ day-khong-phai-json"u8.ToArray() : JsonSerializer.SerializeToUtf8Bytes(task);
        var props = new BasicProperties
        {
            MessageId = task.TaskId, ContentType = "application/json", Persistent = true
        };
        await channel.BasicPublishAsync("", QueueNames.TaskQueue, true, props, body, ct);
        Console.WriteLine(malformed ? "Da gui JSON hong" :
            $"Da gui {task.TaskId}: {task.TaskName}, priority={priority} ({body.Length} byte)");
    }
    Console.WriteLine($"{count} message -> {QueueNames.TaskQueue}");
    return 0;
}
catch (Exception ex) when (ex is RabbitMQClientException or IOException or OperationCanceledException)
{
    Console.Error.WriteLine($"{ex.GetType().Name}: {ex.Message}");
    return 1;
}
