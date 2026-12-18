using Bai6.Contracts;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<RabbitPublisher>();
var app = builder.Build();
app.MapGet("/", () => Results.Ok(new { service = "Submission.Api", queue = RabbitPublisher.QueueName }));
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, RabbitPublisher publisher) =>
{
    if (string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText))
        return Results.BadRequest(new { error = "studentId và answerText là bắt buộc." });
    if (request.Priority is < 1 or > 3)
        return Results.BadRequest(new { error = "priority chỉ nhận 1 (thường), 2 (cao), 3 (khẩn)." });
    var id = Random.Shared.Next(1000, 9999);
    try
    {
        await publisher.PublishAsync(new GradingJobMessage(id, request.AssignmentId, request.StudentId, request.AnswerText, request.Priority));
        return Results.Accepted($"/api/submissions/{id}", new SubmissionAcceptedResponse(id, $"/api/submissions/{id}", request.Priority));
    }
    catch (RabbitMQ.Client.Exceptions.BrokerUnreachableException) { return Results.StatusCode(503); }
});
app.MapGet("/api/submissions/{id:int}", (int id) => Results.Ok(new { submissionId = id, status = "Processing" }));
app.Run();

sealed class RabbitPublisher : IDisposable
{
    public const string QueueName = "grading.jobs";
    private readonly RabbitMQ.Client.IConnection _connection;
    private readonly RabbitMQ.Client.IModel _channel;
    public RabbitPublisher(IConfiguration configuration)
    {
        var factory = new RabbitMQ.Client.ConnectionFactory { Uri = new Uri(configuration["RabbitMq:Uri"] ?? "amqp://guest:guest@localhost:5672/") };
        _connection = factory.CreateConnection(); _channel = _connection.CreateModel();
        _channel.QueueDeclare(QueueName, durable: true, exclusive: false, autoDelete: false, arguments: new Dictionary<string, object> { ["x-max-priority"] = 3 });
    }
    public Task PublishAsync(GradingJobMessage job)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(job);
        var props = _channel.CreateBasicProperties(); props.Persistent = true; props.Priority = (byte)job.Priority;
        _channel.BasicPublish("", QueueName, mandatory: false, props, body); return Task.CompletedTask;
    }
    public void Dispose() { _channel.Dispose(); _connection.Dispose(); }
}
