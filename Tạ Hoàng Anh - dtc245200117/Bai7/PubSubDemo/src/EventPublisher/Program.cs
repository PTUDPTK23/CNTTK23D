using EventContracts;
using RabbitMQ.Client;

var hostName = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";

var factory = new ConnectionFactory
{
    HostName = hostName,
    ClientProvidedName = $"EventPublisher-{StudentInfo.Mssv}"
};

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false,
    arguments: null);

Console.WriteLine($"{StudentInfo.Tag} EventPublisher da khai bao exchange {EventNames.Exchange} (topic, durable=true, autoDelete=false).");
Console.WriteLine($"{StudentInfo.Tag} Nhan Enter de thoat...");
Console.ReadLine();
