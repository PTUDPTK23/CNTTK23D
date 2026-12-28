using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Collections.Concurrent;
using System.Text.Json;
var builder=WebApplication.CreateBuilder(args);
if(args.Contains("--health")){try{using var probe=new HttpClient{Timeout=TimeSpan.FromSeconds(3)};return (await probe.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode?0:1;}catch{return 1;}}
builder.WebHost.UseUrls(builder.Configuration["Urls"]??"http://+:8080");builder.Logging.AddJsonConsole();builder.Services.AddHealthChecks();
var store=new ConcurrentDictionary<long,GradedEvent>();builder.Services.AddSingleton(store);builder.Services.AddHostedService<GradedEventSubscriber>();
var app=builder.Build();app.MapHealthChecks("/health");app.MapGet("/",()=>Results.Ok(new{service="Notification.Api",student=StudentInfo.Mssv,machine=Environment.MachineName}));app.MapGet("/api/submissions/{id:long}/notifications",(long id,ConcurrentDictionary<long,GradedEvent> data)=>data.TryGetValue(id,out var result)?Results.Ok(new{submissionId=result.SubmissionId,status="Graded",score=result.Score,feedback=result.Feedback,studentId=result.StudentId,gradedAt=result.GradedAt}):Results.Ok(new{submissionId=id,status="Processing"}));app.Run();return 0;

sealed class GradedEventSubscriber(ILogger<GradedEventSubscriber> logger,ConcurrentDictionary<long,GradedEvent> store,IConfiguration config):BackgroundService{
 protected override async Task ExecuteAsync(CancellationToken stoppingToken){var host=config["RabbitMq:HostName"]??"localhost";var backoffs=new[]{1,2,4,8};while(!stoppingToken.IsCancellationRequested){try{var factory=new ConnectionFactory{HostName=host,UserName=config["RabbitMq:UserName"]??"guest",Password=config["RabbitMq:Password"]??"guest",AutomaticRecoveryEnabled=true};await using var connection=await factory.CreateConnectionAsync(stoppingToken);await using var channel=await connection.CreateChannelAsync(cancellationToken:stoppingToken);await channel.ExchangeDeclareAsync("edusubmit.submission.events",ExchangeType.Fanout,durable:true,cancellationToken:stoppingToken);await channel.QueueDeclareAsync("edusubmit.notification.results",durable:true,exclusive:false,autoDelete:false,cancellationToken:stoppingToken);await channel.QueueBindAsync("edusubmit.notification.results","edusubmit.submission.events","",cancellationToken:stoppingToken);var consumer=new AsyncEventingBasicConsumer(channel);consumer.ReceivedAsync+=async(_,ea)=>{try{var item=JsonSerializer.Deserialize<GradedEvent>(ea.Body.Span);if(item is not null)store[item.SubmissionId]=item;await channel.BasicAckAsync(ea.DeliveryTag,false,stoppingToken);}catch(Exception ex){logger.LogError(ex,"Cannot store grading event");await channel.BasicNackAsync(ea.DeliveryTag,false,true,stoppingToken);}};await channel.BasicConsumeAsync("edusubmit.notification.results",false,consumer,stoppingToken);logger.LogInformation("Notification subscriber connected [{Student}]",StudentInfo.Mssv);await Task.Delay(Timeout.Infinite,stoppingToken);}catch(OperationCanceledException)when(stoppingToken.IsCancellationRequested){break;}catch(Exception ex){logger.LogWarning(ex,"RabbitMQ unavailable; subscriber retries [{Student}]",StudentInfo.Mssv);var wait=backoffs[Math.Min(attempt++,backoffs.Length-1)]+Random.Shared.NextDouble();await Task.Delay(TimeSpan.FromSeconds(wait),stoppingToken);}}}
 private int attempt=0;
}


