using EduSubmit.Contracts;
using RabbitMQ.Client;
using System.Text.Json;
var builder=WebApplication.CreateBuilder(args);
if(args.Contains("--health")){try{using var probe=new HttpClient{Timeout=TimeSpan.FromSeconds(3)};return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode?0:1;}catch{return 1;}}
builder.WebHost.UseUrls(builder.Configuration["Urls"]??"http://+:8080");
builder.Logging.AddJsonConsole();
builder.Services.AddHealthChecks();
var app=builder.Build();
var sequence=0L; var last=long.Parse(StudentInfo.Mssv[^4..]);
var known=new System.Collections.Concurrent.ConcurrentDictionary<long,DateTimeOffset>();
app.MapHealthChecks("/health");
app.MapGet("/",()=>Results.Text($"Submission.Api (Bai 8) {StudentInfo.Mssv} dang chay tren may {Environment.MachineName}."));
app.MapPost("/api/submissions",async(SubmissionRequest request,IConfiguration config,HttpContext context,ILoggerFactory logs)=>{
 if(request.AssignmentId<=0||string.IsNullOrWhiteSpace(request.StudentId)||string.IsNullOrWhiteSpace(request.AnswerText))return Results.BadRequest(new{error="assignmentId, studentId va answerText la bat buoc."});
 var id=last*100+Interlocked.Increment(ref sequence); var host=config["RabbitMq:HostName"]??"localhost"; var job=new SubmissionJob(id,request.AssignmentId,request.StudentId,request.AnswerText); var body=JsonSerializer.SerializeToUtf8Bytes(job);
 try { var factory=new ConnectionFactory{HostName=host,UserName=config["RabbitMq:UserName"]??"guest",Password=config["RabbitMq:Password"]??"guest",AutomaticRecoveryEnabled=true}; await using var connection=await factory.CreateConnectionAsync(context.RequestAborted); await using var channel=await connection.CreateChannelAsync(cancellationToken:context.RequestAborted); await channel.QueueDeclareAsync("edusubmit.grading.jobs",durable:true,exclusive:false,autoDelete:false,cancellationToken:context.RequestAborted); var props=new BasicProperties{DeliveryMode=DeliveryModes.Persistent,MessageId=id.ToString()}; await channel.BasicPublishAsync("","edusubmit.grading.jobs",false,props,body,context.RequestAborted); known[id]=DateTimeOffset.UtcNow; return Results.Accepted($"/api/submissions/{id}",new{submissionId=id,status="Processing",studentId=StudentInfo.Mssv}); }
 catch(Exception ex){logs.CreateLogger("Submission.Api").LogError(ex,"Khong gui duoc job {SubmissionId} qua RabbitMQ",id);return Results.Problem(title:"RabbitMQ chua san sang",detail:ex.Message,statusCode:503);}
});
app.MapGet("/api/submissions/{id:long}",(long id)=>known.ContainsKey(id)?Results.Ok(new{submissionId=id,status="Processing"}):Results.NotFound());
app.Run();return 0;


