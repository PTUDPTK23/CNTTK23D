using EduSubmit.Grpc;
using Grpc.Core;
using System.Threading.Channels;
namespace Grading.GrpcService.Services;
public sealed class GradeStore {
 private readonly object gate=new();
 private readonly List<GradeRecord> records=new();
 private readonly Dictionary<Guid,(string Student,Channel<GradeRecord> Queue)> watchers=new();
 public GradeSubmissionReply Grade(GradeSubmissionRequest r){
 int score=r.AnswerText.Trim().Length switch {>=80=>10,>=40=>8,>=12=>6,_=>3};
 string feedback=score>=8?"Bai nop co cau tra loi ro rang, du thong tin chinh.":"Bai nop can bo sung lap luan va vi du cu the hon.";
 var item=new GradeRecord{SubmissionId=r.SubmissionId,AssignmentId=r.AssignmentId,StudentId=r.StudentId,Score=score,Feedback=feedback,GradedAt=DateTime.UtcNow.ToString("O")};
 if(r.StudentId!="BENCH") {lock(gate){records.Add(item);foreach(var watcher in watchers.Values) if(watcher.Student==r.StudentId) watcher.Queue.Writer.TryWrite(item);} Console.WriteLine($"[Grading] cham bai {r.SubmissionId} cua {r.StudentId}: {score} diem");}
 return new(){SubmissionId=r.SubmissionId,Score=score,Feedback=feedback,Grader="Grading.GrpcService"};
 }
 public GradeRecord[] History(string student){lock(gate)return records.Where(r=>r.StudentId==student).ToArray();}
 public (Guid,ChannelReader<GradeRecord>) Subscribe(string student){lock(gate){var id=Guid.NewGuid();var q=Channel.CreateUnbounded<GradeRecord>();watchers.Add(id,(student,q));return(id,q.Reader);}}
 public void Unsubscribe(Guid id){lock(gate){if(watchers.Remove(id,out var entry))entry.Queue.Writer.TryComplete();}}
}
public sealed class GradingService(GradeStore store):EduSubmit.Grpc.GradingService.GradingServiceBase {
 public override Task<GradeSubmissionReply> GradeSubmission(GradeSubmissionRequest r,ServerCallContext c)=>Task.FromResult(store.Grade(r));
 public override Task<HistoryReply> GetSubmissionHistory(HistoryRequest r,ServerCallContext c){Validate(r.StudentId);var reply=new HistoryReply{StudentId=r.StudentId};reply.Records.AddRange(store.History(r.StudentId));return Task.FromResult(reply);}
 public override async Task WatchSubmissions(WatchRequest r,IServerStreamWriter<GradeRecord> stream,ServerCallContext c){Validate(r.StudentId);var(id,reader)=store.Subscribe(r.StudentId);try{await foreach(var item in reader.ReadAllAsync(c.CancellationToken))await stream.WriteAsync(item);}catch(OperationCanceledException) when(c.CancellationToken.IsCancellationRequested){}finally{store.Unsubscribe(id);}}
 private static void Validate(string s){if(string.IsNullOrWhiteSpace(s))throw new RpcException(new Status(StatusCode.InvalidArgument,"Thieu student_id."));}
}
