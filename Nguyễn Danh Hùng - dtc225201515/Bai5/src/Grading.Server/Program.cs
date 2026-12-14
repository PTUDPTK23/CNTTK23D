using EduGrpc;
using Grpc.Core;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using System.Collections.Concurrent;
using System.Threading.Channels;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o => o.ListenLocalhost(5000, lo => lo.Protocols = HttpProtocols.Http1AndHttp2));
builder.Services.AddGrpc(); builder.Services.AddSingleton<SubmissionStore>();
var app = builder.Build(); app.MapGrpcService<GradingServiceImpl>(); app.MapGrpcService<NotificationServiceImpl>();
app.MapGet("/", () => Results.Ok(new { service = "EduSubmit gRPC", grpc = "localhost:5000", rest = "/api/grading" }));
app.MapPost("/api/grading", (GradeRequest request, SubmissionStore store) => string.IsNullOrWhiteSpace(request.StudentId) ? Results.BadRequest(new { error = "student_id is required" }) : Results.Ok(store.Grade(request)));
app.Run();

sealed class SubmissionStore
{
    private readonly ConcurrentDictionary<string, List<GradeRecord>> _history = new();
    private readonly ConcurrentDictionary<string, Channel<GradeRecord>> _channels = new();
    public GradeReply Grade(GradeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.StudentId)) throw new ArgumentException("student_id is required");
        var score = Math.Clamp(request.AnswerText.Length / 10, 0, 10); var id = Guid.NewGuid().ToString("N")[..8];
        var record = new GradeRecord { SubmissionId = id, AssignmentId = request.AssignmentId, StudentId = request.StudentId, Score = score, Feedback = score >= 5 ? "Đạt" : "Cần bổ sung", GradedAt = DateTimeOffset.UtcNow.ToString("O") };
        _history.AddOrUpdate(request.StudentId, _ => [record], (_, list) => { lock (list) list.Add(record); return list; });
        if (_channels.TryGetValue(request.StudentId, out var channel)) channel.Writer.TryWrite(record);
        return new GradeReply { SubmissionId = id, StudentId = request.StudentId, Score = score, Feedback = record.Feedback, GradedAt = record.GradedAt };
    }
    public IReadOnlyList<GradeRecord> History(string id) => _history.TryGetValue(id, out var list) ? list.ToArray() : [];
    public Channel<GradeRecord> Subscribe(string id) => _channels.GetOrAdd(id, _ => Channel.CreateUnbounded<GradeRecord>());
    public void Unsubscribe(string id) => _channels.TryRemove(id, out _);
}
sealed class GradingServiceImpl(SubmissionStore store) : GradingService.GradingServiceBase
{
    public override Task<GradeReply> GradeSubmission(GradeRequest request, ServerCallContext context) => Task.FromResult(store.Grade(request));
    public override Task<HistoryReply> GetSubmissionHistory(HistoryRequest request, ServerCallContext context)
    { if (string.IsNullOrWhiteSpace(request.StudentId)) throw new RpcException(new Status(StatusCode.InvalidArgument, "student_id is required")); var r = new HistoryReply { StudentId = request.StudentId }; r.Records.AddRange(store.History(request.StudentId)); return Task.FromResult(r); }
    public override async Task WatchSubmissions(WatchRequest request, IServerStreamWriter<GradeRecord> responseStream, ServerCallContext context)
    { var ch = store.Subscribe(request.StudentId); try { await foreach (var r in ch.Reader.ReadAllAsync(context.CancellationToken)) await responseStream.WriteAsync(r); } catch (OperationCanceledException) { } finally { store.Unsubscribe(request.StudentId); } }
}
sealed class NotificationServiceImpl : NotificationService.NotificationServiceBase
{
    public override Task<SendNotificationReply> SendNotification(SendNotificationRequest request, ServerCallContext context) => Task.FromResult(new SendNotificationReply { Accepted = true, NotificationId = Guid.NewGuid().ToString("N")[..8] });
    public override async Task WatchNotifications(WatchNotificationsRequest request, IServerStreamWriter<Notification> responseStream, ServerCallContext context) { await responseStream.WriteAsync(new Notification { Id = "demo", StudentId = request.StudentId, Message = "Kênh thông báo đã mở", Kind = NotificationKind.Announcement, CreatedAt = DateTimeOffset.UtcNow.ToString("O") }); await Task.Delay(Timeout.Infinite, context.CancellationToken); }
}
