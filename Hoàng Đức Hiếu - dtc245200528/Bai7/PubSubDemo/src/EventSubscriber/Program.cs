using RabbitMQ.Client.Events;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var pattern = args.FirstOrDefault() ?? "order.*";
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventSubscriber-{pattern}-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);

var queue = (await channel.QueueDeclareAsync("", durable: false, exclusive: true, autoDelete: true)).QueueName;
await channel.QueueBindAsync(queue, EventNames.Exchange, pattern);
Console.WriteLine($"{StudentInfo.Tag} {queue} bind {pattern}");
await Task.Delay(Timeout.Infinite);
