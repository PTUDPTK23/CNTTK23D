using RabbitMQ.Client;

namespace Conference.Messaging;

public static class BrokerSettings
{
    public static ConnectionFactory CreateFactory()
    {
        // Docker publishes the local broker on IPv4.
        var factory = new ConnectionFactory { HostName = "127.0.0.1" };
        string? uri = Environment.GetEnvironmentVariable("CONFERENCE_RABBITMQ_URI");
        if (!string.IsNullOrWhiteSpace(uri))
            factory.Uri = new Uri(uri);
        return factory;
    }
}
