using EventContracts;
using RabbitMQ.Client;

var factory = new ConnectionFactory
{
    HostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost",
    ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
await channel.ExchangeDeclareAsync(EventNames.Exchange, ExchangeType.Topic, durable: true, autoDelete: false);
Console.WriteLine($"{StudentInfo.Tag} Exchange: {EventNames.Exchange} (topic)");
Console.ReadLine();
