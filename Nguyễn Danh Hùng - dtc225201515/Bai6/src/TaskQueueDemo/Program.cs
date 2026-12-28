using System.Text.Json;
using Bai6.Contracts;
using RabbitMQ.Client;

var count = int.TryParse(args.FirstOrDefault(), out var n) ? n : 10;
var factory = new ConnectionFactory { Uri = new Uri(Environment.GetEnvironmentVariable("RABBITMQ_URI") ?? "amqp://guest:guest@localhost:5672/") };
using var connection = factory.CreateConnection(); using var channel = connection.CreateModel();
channel.QueueDeclare("grading.jobs", true, false, false, new Dictionary<string, object> { ["x-max-priority"] = 3 });
for (var i = 1; i <= count; i++)
{
    var priority = i is 3 or 9 ? 3 : 1;
    var job = new GradingJobMessage(1000 + i, 2000 + i, $"SV{i:000}", $"answer-{i}", priority);
    var props = channel.CreateBasicProperties(); props.Persistent = true; props.Priority = (byte)priority;
    channel.BasicPublish("", "grading.jobs", props, JsonSerializer.SerializeToUtf8Bytes(job));
    Console.WriteLine($"Published #{job.SubmissionId} priority={priority}");
}
