using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

var url = args.FirstOrDefault() ?? "http://localhost:5300/hubs/submissions";
var connection = new HubConnectionBuilder().WithUrl(url).WithAutomaticReconnect().Build();
connection.On<SubmissionGraded>("SubmissionGraded", result =>
{
    Console.WriteLine("{0} Da nhan SignalR: submission {1}, student={2}, status={3}, score={4}",
        StudentInfo.Tag, result.SubmissionId, result.StudentId, result.Status, result.Score);
});
Console.WriteLine("{0} Dang ket noi {1}", StudentInfo.Tag, url);
await connection.StartAsync();
Console.WriteLine("{0} Da ket noi SignalR. Nhan Ctrl+C de dung.", StudentInfo.Tag);
var stopped = new TaskCompletionSource();
Console.CancelKeyPress += (_, eventArgs) => { eventArgs.Cancel = true; stopped.TrySetResult(); };
await stopped.Task;
await connection.DisposeAsync();
