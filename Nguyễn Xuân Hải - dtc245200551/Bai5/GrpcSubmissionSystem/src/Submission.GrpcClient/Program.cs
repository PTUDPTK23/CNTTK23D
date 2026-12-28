using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;
using System.Text.Json;
using System.Text;
using System.Net.Http.Json;
using System.Diagnostics;
using var channel=GrpcChannel.ForAddress("http://localhost:5101");
var client=new GradingService.GradingServiceClient(channel);
var req=new GradeSubmissionRequest{SubmissionId=1001,AssignmentId=1,StudentId="SV001",AnswerText="gRPC dung hop dong .proto de tao client stub va server stub."};
if(args.FirstOrDefault()=="watch") {using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(30));using var call=client.WatchSubmissions(new(){StudentId=args.ElementAtOrDefault(1)??"SV001"},cancellationToken:cts.Token);try{await foreach(var item in call.ResponseStream.ReadAllAsync())Console.WriteLine($"[luong] bai {item.SubmissionId}: {item.Score} diem luc {item.GradedAt}");}catch(RpcException ex) when(ex.StatusCode==StatusCode.Cancelled){}return;}
var json=new JsonSerializerOptions(JsonSerializerDefaults.Web);
if(args.FirstOrDefault()=="bench"){
 req.StudentId="BENCH";using var http=new HttpClient();
 await client.GradeSubmissionAsync(req);using(var warm=await http.PostAsJsonAsync("http://localhost:5102/api/grading",req,json))warm.EnsureSuccessStatusCode();
 long restBytes=0,grpcBytes=0; var sw=Stopwatch.StartNew();
 for(int i=0;i<100;i++){using var res=await http.PostAsJsonAsync("http://localhost:5102/api/grading",req,json);res.EnsureSuccessStatusCode();restBytes+=Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(req,json))+(await res.Content.ReadAsByteArrayAsync()).Length;}
 Console.WriteLine($"REST payload 100 calls: {restBytes} B, {sw.Elapsed.TotalMilliseconds:F2} ms");sw.Restart();
 for(int i=0;i<100;i++){var res=await client.GradeSubmissionAsync(req);grpcBytes+=req.CalculateSize()+res.CalculateSize()+10;}
 Console.WriteLine($"gRPC framed payload 100 calls: {grpcBytes} B, {sw.Elapsed.TotalMilliseconds:F2} ms; ratio {100.0*grpcBytes/restBytes:F1}%");return;}
var reply=await client.GradeSubmissionAsync(req,deadline:DateTime.UtcNow.AddSeconds(3));
Console.WriteLine($"Grade: {reply.Score}, {reply.Grader}");
Console.WriteLine($"Request JSON {Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(req,json))} B | Protobuf {req.CalculateSize()+5} B");
Console.WriteLine($"Reply JSON {Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(reply,json))} B | Protobuf {reply.CalculateSize()+5} B");
var history=await client.GetSubmissionHistoryAsync(new(){StudentId="SV001"});foreach(var item in history.Records)Console.WriteLine($"History: {item.SubmissionId}: {item.Score}");
try{await client.GetSubmissionHistoryAsync(new());}catch(RpcException ex){Console.WriteLine(ex.StatusCode);}
