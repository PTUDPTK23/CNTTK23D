using EventContracts;
using RabbitMQ.Client;

var pattern = args.FirstOrDefault() ?? "order.*";
var queue = "demo.subscriber." + pattern.Replace("*", "star").Replace("#", "hash");
var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventSubscriber-{pattern}-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
await channel.QueueDeclareAsync(queue, durable: false, exclusive: true, autoDelete: true);
await channel.QueueBindAsync(queue, EventNames.Exchange, pattern);
Console.WriteLine($"{StudentInfo.Tag} {EventNames.Exchange} | pattern={pattern}");
Console.WriteLine($"{StudentInfo.Tag} Queue: {queue}");
Console.ReadLine();
