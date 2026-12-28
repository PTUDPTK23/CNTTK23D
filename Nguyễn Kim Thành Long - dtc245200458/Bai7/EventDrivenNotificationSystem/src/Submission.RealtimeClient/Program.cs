using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

var hubUrl = Environment.GetEnvironmentVariable("NotificationHubUrl")
    ?? "http://localhost:5300/hubs/submissions";

await using var connection = new HubConnectionBuilder()
    .WithUrl(hubUrl)
    .WithAutomaticReconnect()
    .Build();

connection.On<SubmissionNotification>("SubmissionGraded", notification =>
{
    Console.WriteLine(
        $"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] SignalR: submission {notification.SubmissionId} da cham xong, score={notification.Score}, status={notification.Status}");
});

await connection.StartAsync();
Console.WriteLine($"{StudentInfo.Tag} Da ket noi SignalR: {hubUrl}");
Console.WriteLine($"{StudentInfo.Tag} Nhan Ctrl+C de dung client.");
await Task.Delay(Timeout.InfiniteTimeSpan);
