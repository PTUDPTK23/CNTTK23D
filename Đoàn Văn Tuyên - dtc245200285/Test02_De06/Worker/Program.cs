using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<TicketConsumer>();
using var host = builder.Build();
host.Run();

public sealed class TicketConsumer : BackgroundService
{
    private const string QueueName = "conference.tickets";
    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "localhost" };
        _connection = await factory.CreateConnectionAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await _channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false,
            arguments: null, cancellationToken: stoppingToken);
        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var ticket = JsonSerializer.Deserialize<TicketMessage>(ea.Body.Span)
                    ?? throw new JsonException("Thông điệp JSON rỗng.");
                if (string.IsNullOrWhiteSpace(ticket.TicketId) ||
                    string.IsNullOrWhiteSpace(ticket.OrganizationName) || ticket.TicketCount < 1)
                    throw new JsonException("Thiếu trường bắt buộc hoặc số vé không hợp lệ.");

                Console.WriteLine($"Đã nhận phiếu {ticket.TicketId}: {ticket.OrganizationName}, {ticket.TicketCount} vé.");
                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (JsonException ex)
            {
                Console.Error.WriteLine($"JSON không hợp lệ, loại bỏ thông điệp: {ex.Message}");
                await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false,
                    cancellationToken: stoppingToken);
            }
        };

        await _channel.BasicConsumeAsync(queue: QueueName, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);
        Console.WriteLine($"Worker đang nghe hàng đợi {QueueName}.");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
        await base.StopAsync(cancellationToken);
    }
}

public sealed record TicketMessage(string TicketId, string OrganizationName, int TicketCount);

