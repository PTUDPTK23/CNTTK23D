using System.Text.Json;
using RabbitMQ.Client;

namespace Bai7.Common;

internal static class Broker
{
    public static Task<IConnection> ConnectAsync(string name, CancellationToken ct = default) =>
        new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "127.0.0.1",
            Port = int.Parse(Environment.GetEnvironmentVariable("RabbitMQ__Port") ?? "5677"),
            ClientProvidedName = $"{name}-{StudentInfo.Mssv}",
            RequestedConnectionTimeout = TimeSpan.FromSeconds(3)
        }.CreateConnectionAsync(ct);

    public static Task<IChannel> OpenPublisherAsync(IConnection connection, CancellationToken ct = default) =>
        connection.CreateChannelAsync(new CreateChannelOptions(true, true), ct);

    public static Task DeclareTopicAsync(IChannel channel, string exchange, CancellationToken ct = default) =>
        channel.ExchangeDeclareAsync(exchange, ExchangeType.Topic, durable: true, cancellationToken: ct);

    public static Task<QueueDeclareOk> DeclareQueueAsync(IChannel channel, string queue, CancellationToken ct = default) =>
        channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);

    public static async Task BindAsync(IChannel channel, string exchange, string queue, string pattern,
        CancellationToken ct = default)
    {
        await DeclareTopicAsync(channel, exchange, ct);
        await DeclareQueueAsync(channel, queue, ct);
        await channel.QueueBindAsync(queue, exchange, pattern, cancellationToken: ct);
    }

    public static ValueTask PublishAsync<T>(IChannel channel, string exchange, string key, string messageId,
        T message, bool mandatory = false, CancellationToken ct = default) =>
        channel.BasicPublishAsync(exchange, key, mandatory, new BasicProperties
        {
            MessageId = messageId,
            ContentType = "application/json",
            Persistent = true
        }, JsonSerializer.SerializeToUtf8Bytes(message), ct);

    public static T? Read<T>(ReadOnlyMemory<byte> body) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(body.Span);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
