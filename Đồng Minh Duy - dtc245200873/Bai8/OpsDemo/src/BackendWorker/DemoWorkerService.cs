using Shared;
public sealed class DemoWorkerService(ILogger<DemoWorkerService> log):BackgroundService{protected override async Task ExecuteAsync(CancellationToken ct){log.LogInformation("{Tag} Worker bat dau. PID={Pid}",StudentInfo.Tag,Environment.ProcessId);while(!ct.IsCancellationRequested){await Task.Delay(5000,ct);log.LogInformation("{Tag} Xu ly task nen",StudentInfo.Tag);}}}
