using OpsDemo.Shared;

Console.WriteLine($"[{StudentInfo.Mssv}] Worker started, job={StudentInfo.JobCode}");

while (true)
{
    Console.WriteLine($"[{StudentInfo.Mssv}] heartbeat job={StudentInfo.JobCode} at {DateTime.UtcNow:O}");
    await Task.Delay(TimeSpan.FromSeconds(10));
}
