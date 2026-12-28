using System.Text; using System.Text.Json; using EduSubmit.Contracts; using RabbitMQ.Client;
var builder = WebApplication.CreateBuilder(args); builder.Services.AddSingleton<EventBus>(); var app = builder.Build();
app.MapGet("/", () => Results.Ok(new { service = "Submission.Api (Bai 7)", student = StudentInfo.Mssv, status = "running" }));
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", student = StudentInfo.Mssv }));
app.MapGet("/health/ready", () => Results.Ok(new { status = "Ready" }));
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request, EventBus bus) =>
{
    if (request.AssignmentId <= 0 || string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.AnswerText)) return Results.BadRequest(new { error = "assignmentId, studentId, answerText là bắt buộc" });
    var id = int.Parse(StudentInfo.Last4 + Random.Shared.Next(10, 99)); var received = new SubmissionReceivedEvent(id, request.AssignmentId, request.StudentId, DateTimeOffset.UtcNow, $"EVT-{StudentInfo.Last4}-{Guid.NewGuid():N}" );
    try { bus.PublishJob(new GradingJobMessage(id, request.AssignmentId, request.StudentId, request.AnswerText)); bus.Publish(received, MessagingNames.SubmissionReceivedRoutingKey); return Results.Accepted($"/api/submissions/{id}", new SubmissionAcceptedResponse(id, "Processing", $"/api/submissions/{id}")); }
    catch (RabbitMQ.Client.Exceptions.BrokerUnreachableException) { return Results.StatusCode(503); }
});
app.MapGet("/api/submissions/{id:int}", (int id) => Results.Ok(new { submissionId = id, status = "Processing" })); app.Run();
sealed class EventBus : IDisposable
{
    readonly IConnection connection; readonly IModel channel; public EventBus(IConfiguration c) { var f = new ConnectionFactory { HostName = c["RabbitMq:HostName"] ?? "localhost", ClientProvidedName = $"Submission.Api-{StudentInfo.Mssv}" }; connection=f.CreateConnection(); channel=connection.CreateModel(); channel.QueueDeclare(MessagingNames.GradingQueue,true,false,false); channel.ExchangeDeclare(MessagingNames.SubmissionEventsExchange,ExchangeType.Topic,true,false); }
    public void PublishJob(GradingJobMessage job) { var p=channel.CreateBasicProperties(); p.Persistent=true; channel.BasicPublish("",MessagingNames.GradingQueue,false,p,Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job))); }
    public void Publish(SubmissionReceivedEvent evt,string key) { var p=channel.CreateBasicProperties(); p.Persistent=true; p.MessageId=evt.EventId; channel.BasicPublish(MessagingNames.SubmissionEventsExchange,key,false,p,Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt))); }
    public void Dispose(){channel.Dispose();connection.Dispose();}
}
