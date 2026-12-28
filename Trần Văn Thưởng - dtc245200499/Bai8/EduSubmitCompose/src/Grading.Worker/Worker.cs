using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text.Json;
sealed class Worker(ILogger<Worker> logger,IConfiguration config):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var host=Environment.GetEnvironmentVariable("RabbitMq__HostName")??config["RabbitMq:HostName"]??"localhost";
        var factory=new ConnectionFactory{HostName=host,UserName=config["RabbitMq:UserName"]??"guest",Password=config["RabbitMq:Password"]??"guest",AutomaticRecoveryEnabled=true};
        logger.LogInformation("Connecting grading worker to {Host} [{Student}]", host, StudentInfo.Mssv);
        await using var connection=await factory.CreateConnectionAsync(stoppingToken);
        await using var channel=await connection.CreateChannelAsync(cancellationToken:stoppingToken);
        await channel.QueueDeclareAsync("edusubmit.grading.jobs",durable:true,exclusive:false,autoDelete:false,cancellationToken:stoppingToken);
        await channel.ExchangeDeclareAsync("edusubmit.submission.events",ExchangeType.Fanout,durable:true,cancellationToken:stoppingToken);
        await channel.BasicQosAsync(0,1,false,stoppingToken);
        var consumer=new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync+=async(_,ea)=>{
            try{
                var job=JsonSerializer.Deserialize<SubmissionJob>(ea.Body.Span)??throw new InvalidDataException("Invalid job");
                await Task.Delay(TimeSpan.FromSeconds(2),stoppingToken);
                var text=job.AnswerText.Trim();var score=text.Length>=80?10:text.Length>=40?8:text.Length>=12?6:3;
                var result=new GradedEvent(job.SubmissionId,score,$"Da cham {text.Length} ky tu.",job.StudentId,DateTimeOffset.UtcNow);
                var props=new BasicProperties{DeliveryMode=DeliveryModes.Persistent,MessageId=job.SubmissionId.ToString()};
                await channel.BasicPublishAsync("edusubmit.submission.events","",false,props,JsonSerializer.SerializeToUtf8Bytes(result),stoppingToken);
                await channel.BasicAckAsync(ea.DeliveryTag,false,stoppingToken);
                logger.LogInformation("Graded submission {SubmissionId} score {Score} [{Student}]",job.SubmissionId,score,StudentInfo.Mssv);
            }catch(Exception ex){logger.LogError(ex,"Grading failed; requeue");await channel.BasicNackAsync(ea.DeliveryTag,false,true,stoppingToken);}
        };
        await channel.BasicConsumeAsync("edusubmit.grading.jobs",false,consumer,stoppingToken);
        logger.LogInformation("Grading worker connected to {Host} [{Student}]",host,StudentInfo.Mssv);
        try{await Task.Delay(Timeout.Infinite,stoppingToken);}catch(OperationCanceledException)when(stoppingToken.IsCancellationRequested){}
    }
}
