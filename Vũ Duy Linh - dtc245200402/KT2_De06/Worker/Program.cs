using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

Console.OutputEncoding = Encoding.UTF8;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<TicketWorkerService>();

using var host = builder.Build();
await host.RunAsync();

public sealed record TicketMessage(
    [property: JsonPropertyName("ticketCode")] string TicketCode,
    [property: JsonPropertyName("unitName")] string UnitName,
    [property: JsonPropertyName("quantity")] int Quantity);

public sealed class TicketWorkerService : BackgroundService
{
    private const string QueueName = "conference.tickets";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };
    private readonly ILogger<TicketWorkerService> _logger;

    public TicketWorkerService(ILogger<TicketWorkerService> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "localhost" };

        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());

            try
            {
                var ticket = JsonSerializer.Deserialize<TicketMessage>(json, JsonOptions)
                    ?? throw new JsonException("Dữ liệu JSON rỗng hoặc không đúng định dạng phiếu.");

                Console.WriteLine($"[Worker] Mã phiếu: {ticket.TicketCode} | Đơn vị: {ticket.UnitName} | Số vé: {ticket.Quantity}");

                await channel.BasicAckAsync(
                    deliveryTag: ea.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "JSON sai cú pháp, từ chối thông điệp (requeue=false). Nội dung: {Payload}", json);
                await channel.BasicNackAsync(
                    deliveryTag: ea.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xử lý thông điệp, từ chối thông điệp (requeue=false).");
                await channel.BasicNackAsync(
                    deliveryTag: ea.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation("Worker đang lắng nghe hàng đợi '{QueueName}' trên localhost...", QueueName);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}

