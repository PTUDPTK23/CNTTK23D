using System.Text.Json;
using Bai6.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var workerId = Environment.GetEnvironmentVariable("WORKER_ID") ?? $"W{Random.Shared.Next(1, 99)}";
var delay = int.TryParse(Environment.GetEnvironmentVariable("ACK_DELAY_MS"), out var parsedDelay) ? parsedDelay : 1500;
var stopBeforeAck = Environment.GetEnvironmentVariable("STOP_BEFORE_ACK") == "1";
var factory = new ConnectionFactory { Uri = new Uri(Environment.GetEnvironmentVariable("RABBITMQ_URI") ?? "amqp://guest:guest@localhost:5672/") };
using var connection = factory.CreateConnection();
using var channel = connection.CreateModel();
channel.QueueDeclare("grading.jobs", true, false, false, new Dictionary<string, object> { ["x-max-priority"] = 3 });
var prefetch = ushort.TryParse(Environment.GetEnvironmentVariable("PREFETCH"), out var configuredPrefetch) ? configuredPrefetch : (ushort)1;
channel.BasicQos(0, prefetch, false);
var consumer = new EventingBasicConsumer(channel);
consumer.Received += async (_, ea) =>
{
    var job = JsonSerializer.Deserialize<GradingJobMessage>(ea.Body.Span)!;
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{workerId}] Nhận #{job.SubmissionId} priority={job.Priority}, Unacked, đang chấm...");
    await Task.Delay(delay);
    if (stopBeforeAck) { Console.WriteLine($"[{workerId}] Dừng trước ACK #{job.SubmissionId}"); return; }
    channel.BasicAck(ea.DeliveryTag, false);
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{workerId}] Đã chấm #{job.SubmissionId}, ACK");
};
channel.BasicConsume("grading.jobs", autoAck: false, consumer);
Console.WriteLine($"[{workerId}] Grading.Worker listening. prefetch={prefetch}, delay={delay}ms");
await Task.Delay(Timeout.Infinite);
