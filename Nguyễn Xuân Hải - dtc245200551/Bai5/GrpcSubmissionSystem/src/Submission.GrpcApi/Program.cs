using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;
var builder=WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(_=>GrpcChannel.ForAddress(builder.Configuration["GradingUrl"]??"http://localhost:5101"));
builder.Services.AddSingleton(p=>new GradingService.GradingServiceClient(p.GetRequiredService<GrpcChannel>()));
var app=builder.Build(); int nextId=1000;
app.MapGet("/",()=>"Submission.GrpcApi dang chay.");
app.MapPost("/api/submissions",async Task<IResult> (SubmitAssignmentRequest request,GradingService.GradingServiceClient client,CancellationToken ct)=>{
 if(request.AnswerText is null || string.IsNullOrWhiteSpace(request.StudentId) || request.AssignmentId<=0) return Results.BadRequest(new{error="Thieu answerText/studentId hoac assignmentId khong hop le"});
 int id=Interlocked.Increment(ref nextId);
 try{var reply=await client.GradeSubmissionAsync(new(){SubmissionId=id,AssignmentId=request.AssignmentId,StudentId=request.StudentId,AnswerText=request.AnswerText},deadline:DateTime.UtcNow.AddSeconds(3),cancellationToken:ct);return Results.Ok(new SubmissionResult(reply.SubmissionId,reply.Score,reply.Feedback,reply.Grader));}
 catch(RpcException ex){return Results.Problem(title="Dich vu cham bai khong phan hoi",detail=$"gRPC {ex.StatusCode}: {ex.Status.Detail}",statusCode:503);}
}); app.Run();
record SubmitAssignmentRequest(int AssignmentId,string? StudentId,string? AnswerText);
record SubmissionResult(int SubmissionId,int Score,string Feedback,string Grader);
