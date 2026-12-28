using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<KitchenWorker>();
using var host = builder.Build();
await host.RunAsync();

sealed class KitchenWorker : BackgroundService
{
    private const string QueueName = "kitchen.orders";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost"
        };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false,
            arguments: null, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var message = JsonSerializer.Deserialize<MealOrderMessage>(eventArgs.Body.Span);
                if (message is null || string.IsNullOrWhiteSpace(message.TicketId) ||
                    string.IsNullOrWhiteSpace(message.GroupName) || message.MealCount < 1)
                    throw new JsonException("Phieu khong hop le.");

                Console.WriteLine($"[PHIEU] {message.TicketId} | {message.GroupName} | {message.MealCount} suat");
                await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"[JSON LOI] Tu choi phieu, khong dua lai hang doi: {ex.Message}");
                await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WORKER LOI] Se dua phieu lai hang doi: {ex.Message}");
                await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: true);
            }
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer, stoppingToken);
        Console.WriteLine($"Worker dang nghe {QueueName}; Ctrl+C de dung.");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}

sealed record MealOrderMessage(string TicketId, string GroupName, int MealCount);


